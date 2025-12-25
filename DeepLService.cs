using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using DotNetEnv;

namespace MultiLanguageTranslatorApp
{
    public class DeepLService
    {
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl;

        public DeepLService()
        {
            // .env dosyasını yükle
            Env.Load();
            _apiKey = Environment.GetEnvironmentVariable("DEEPL_API_KEY") ?? string.Empty;

            if (string.IsNullOrEmpty(_apiKey))
            {
                throw new Exception("API anahtarı bulunamadı. Lütfen .env dosyasını kontrol edin.");
            }

            if (_apiKey.EndsWith(":fx"))
            {
                _baseUrl = "https://api-free.deepl.com/v2";
            }
            else
            {
                _baseUrl = "https://api.deepl.com/v2";
            }

            _httpClient = new HttpClient();
        }

        public async Task<string> TranslateAsync(string text, string targetLang, string? sourceLang = null)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;

            var requestUrl = $"{_baseUrl}/translate";

            var contentValues = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("auth_key", _apiKey),
                new KeyValuePair<string, string>("text", text),
                new KeyValuePair<string, string>("target_lang", targetLang)
            };

            if (!string.IsNullOrEmpty(sourceLang))
            {
                contentValues.Add(new KeyValuePair<string, string>("source_lang", sourceLang));
            }

            using (var content = new FormUrlEncodedContent(contentValues))
            {
                try
                {
                    var response = await _httpClient.PostAsync(requestUrl, content);
                    
                    if (!response.IsSuccessStatusCode)
                    {
                        var errorContent = await response.Content.ReadAsStringAsync();
                        throw new Exception($"API Hatası: {response.StatusCode} - {errorContent}");
                    }

                    var jsonResponse = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<JObject>(jsonResponse);
                    
                    // DeepL yanıt formatı: { "translations": [ { "detected_source_language": "EN", "text": "..." } ] }
                    var translatedText = result?["translations"]?[0]?["text"]?.ToString();
                    
                    return translatedText ?? "Çeviri alınamadı.";
                }
                catch (Exception ex)
                {
                    throw new Exception($"Çeviri sırasında hata oluştu: {ex.Message}");
                }
            }
        }

        public async Task<List<LanguageInfo>> GetSupportedLanguagesAsync(string type = "target")
        {
            // type: "source" veya "target"
            var requestUrl = $"{_baseUrl}/languages?type={type}&auth_key={_apiKey}";

            try
            {
                var response = await _httpClient.GetAsync(requestUrl);
                
                if (!response.IsSuccessStatusCode)
                {
                    // Fallback listesi veya hata fırlatma
                    // Eğer API çağrısı başarısız olursa, temel dilleri manuel döndürebiliriz
                    return GetDefaultLanguages(); 
                }

                var jsonResponse = await response.Content.ReadAsStringAsync();
                var languages = JsonConvert.DeserializeObject<List<LanguageInfo>>(jsonResponse);
                return languages ?? GetDefaultLanguages();
            }
            catch
            {
                return GetDefaultLanguages();
            }
        }

        private List<LanguageInfo> GetDefaultLanguages()
        {
            return new List<LanguageInfo>
            {
                new LanguageInfo { language = "EN", name = "English" },
                new LanguageInfo { language = "DE", name = "German" },
                new LanguageInfo { language = "FR", name = "French" },
                new LanguageInfo { language = "ES", name = "Spanish" },
                new LanguageInfo { language = "IT", name = "Italian" },
                new LanguageInfo { language = "NL", name = "Dutch" },
                new LanguageInfo { language = "PL", name = "Polish" },
                new LanguageInfo { language = "PT", name = "Portuguese" },
                new LanguageInfo { language = "RU", name = "Russian" },
                new LanguageInfo { language = "JA", name = "Japanese" },
                new LanguageInfo { language = "ZH", name = "Chinese" },
                new LanguageInfo { language = "TR", name = "Turkish" }
            };
        }
    }

    public class LanguageInfo
    {
        public string? language { get; set; }
        public string? name { get; set; }
        
        public override string ToString()
        {
            return name ?? string.Empty;
        }
    }
}
