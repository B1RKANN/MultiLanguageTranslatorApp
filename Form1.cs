using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.ComponentModel;

namespace MultiLanguageTranslatorApp
{
    public partial class Form1 : Form
    {
        private DeepLService? _deepLService;

        public Form1()
        {
            InitializeComponent();
            if (!IsInDesignMode())
            {
                btnTranslate.Click += btnTranslate_Click;
                InitializeDeepLService();
            }
        }

        private static bool IsInDesignMode()
        {
            return LicenseManager.UsageMode == LicenseUsageMode.Designtime;
        }

        private async void InitializeDeepLService()
        {
            try
            {
                _deepLService = new DeepLService();
                await LoadLanguagesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Başlangıç hatası: {ex.Message}\nLütfen .env dosyasını kontrol edin.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                // Servis başlatılamazsa UI'ı kilitleyebiliriz veya tekrar deneme şansı verebiliriz
                btnTranslate.Enabled = false;
            }
        }

        private async Task LoadLanguagesAsync()
        {
            if (_deepLService == null) return;

            try
            {
                // Hedef dilleri yükle
                var targetLanguages = await _deepLService.GetSupportedLanguagesAsync("target");
                
                // Kaynak dilleri yükle (Otomatik algılama ekleyeceğiz)
                var sourceLanguages = await _deepLService.GetSupportedLanguagesAsync("source");

                // Target ComboBox
                cmbTargetLang.DisplayMember = "name";
                cmbTargetLang.ValueMember = "language";
                cmbTargetLang.DataSource = targetLanguages;

                // Varsayılan olarak Türkçe veya İngilizce seçelim
                var defaultTarget = targetLanguages.FirstOrDefault(l => l.language == "TR") ?? targetLanguages.FirstOrDefault();
                if (defaultTarget != null)
                {
                    cmbTargetLang.SelectedItem = defaultTarget;
                }

                // Source ComboBox
                var sourceList = new List<LanguageInfo>
                {
                    new LanguageInfo { language = "", name = "Otomatik Algıla (Auto Detect)" }
                };
                sourceList.AddRange(sourceLanguages);

                cmbSourceLang.DisplayMember = "name";
                cmbSourceLang.ValueMember = "language";
                cmbSourceLang.DataSource = sourceList;
                cmbSourceLang.SelectedIndex = 0; // Otomatik Algıla
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Diller yüklenirken hata oluştu: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void btnTranslate_Click(object? sender, EventArgs e)
        {
            if (_deepLService == null)
            {
                MessageBox.Show("Çeviri servisi başlatılamadı.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string textToTranslate = txtInput.Text.Trim();
            if (string.IsNullOrEmpty(textToTranslate))
            {
                MessageBox.Show("Lütfen çevrilecek metni girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedTarget = cmbTargetLang.SelectedItem as LanguageInfo;
            if (selectedTarget == null)
            {
                MessageBox.Show("Lütfen hedef dili seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedSource = cmbSourceLang.SelectedItem as LanguageInfo;
            string? sourceLangCode = selectedSource?.language; // Boş ise otomatik algıla

            // UI'ı güncelle
            btnTranslate.Enabled = false;
            btnTranslate.Text = "Çevriliyor...";
            txtOutput.Text = "";
            Cursor = Cursors.WaitCursor;

            try
            {
                if (selectedTarget.language == null) throw new Exception("Hedef dil kodu geçersiz.");
                string translatedText = await _deepLService.TranslateAsync(textToTranslate, selectedTarget.language, sourceLangCode);
                txtOutput.Text = translatedText;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Çeviri hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // UI'ı geri yükle
                btnTranslate.Enabled = true;
                btnTranslate.Text = "Çevir";
                Cursor = Cursors.Default;
            }
        }
    }
}
