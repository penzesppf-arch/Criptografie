
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using WinRT.Interop;
using Windows.Storage.Pickers;

namespace cifruBloc
{
    public sealed partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        // SELECTAREA FISIERULUI DE INTRARE
        private async void btnBrowseInput_Click(
            object sender, RoutedEventArgs e)
        {
            try
            {
                FileOpenPicker picker = new FileOpenPicker();
                picker.FileTypeFilter.Add("*");

                var hwnd = WindowNative.GetWindowHandle(this);
                InitializeWithWindow.Initialize(picker, hwnd);

                var file = await picker.PickSingleFileAsync();
                if (file == null)
                    return;

                txtInput.Text = file.Path;

                // Daca fisierul este criptat, propunem
                // automat un nume pentru decriptare.
                if (file.Path.EndsWith(
                    ".enc", StringComparison.OrdinalIgnoreCase))
                {
                    string originalName =
                        Path.GetFileNameWithoutExtension(file.Path);

                    string ext = Path.GetExtension(originalName);
                    string name =
                        Path.GetFileNameWithoutExtension(originalName);

                    if (string.IsNullOrEmpty(name))
                        name = "fisier";

                    if (string.IsNullOrEmpty(ext))
                        ext = ".bin";

                    txtOutput.Text = Path.Combine(
                        Path.GetDirectoryName(file.Path)!,
                        name + "_decriptat" + ext);
                }
                else
                {
                    txtOutput.Text = file.Path + ".enc";
                }

                txtStatus.Text = "Fisierul a fost selectat.";
            }
            catch (Exception ex)
            {
                txtStatus.Text =
                    "Eroare Browse Input: " + ex.Message;
            }
        }

        // SELECTAREA FISIERULUI DE IESIRE
        private async void btnBrowseOutput_Click(
            object sender, RoutedEventArgs e)
        {
            try
            {
                FileSavePicker picker = new FileSavePicker();

                string ext = Path.GetExtension(txtOutput.Text);

                if (string.IsNullOrWhiteSpace(ext) || ext == ".")
                    ext = ".bin";

                picker.FileTypeChoices.Add(
                    "Fisier rezultat",
                    new List<string> { ext });

                string proposedName =
                    Path.GetFileNameWithoutExtension(txtOutput.Text);

                picker.SuggestedFileName =
                    string.IsNullOrWhiteSpace(proposedName)
                    ? "fisier_rezultat"
                    : proposedName;

                var hwnd = WindowNative.GetWindowHandle(this);
                InitializeWithWindow.Initialize(picker, hwnd);

                var file = await picker.PickSaveFileAsync();

                if (file != null)
                {
                    txtOutput.Text = file.Path;
                    txtStatus.Text =
                        "Destinatia a fost selectata.";
                }
            }
            catch (Exception ex)
            {
                txtStatus.Text =
                    "Eroare Browse Output: " + ex.Message;
            }
        }

        // CRIPTAREA FISIERULUI
        private async void btnEncrypt_Click(
            object sender, RoutedEventArgs e)
        {
            SetWorking(true);

            try
            {
                txtStatus.Text = "Se cripteaza fisierul...";

                byte[]? key = string.IsNullOrWhiteSpace(txtKey.Text)
                    ? null
                    : Convert.FromHexString(txtKey.Text.Trim());

                FileCipher.Result result =
                    await FileCipher.EncryptAsync(
                        txtInput.Text,
                        txtOutput.Text,
                        cmbAlgoritm.SelectedIndex,
                        cmbMode.SelectedIndex,
                        cmbPadding.SelectedIndex,
                        key);

                txtKey.Text = Convert.ToHexString(result.Key);
                txtIV.Text = Convert.ToHexString(result.IV);

                txtStatus.Text =
                    "Criptare reusita! Fisier: " + txtOutput.Text +
                    "\nIMPORTANT: pastreaza cheia (Key) pentru decriptare.";
            }
            catch (Exception ex)
            {
                txtStatus.Text =
                    "Eroare la criptare: " + ex.Message;
            }
            finally
            {
                SetWorking(false);
            }
        }

        // DECRIPTAREA FISIERULUI
        private async void btnDecrypt_Click(
            object sender, RoutedEventArgs e)
        {
            SetWorking(true);

            try
            {
                txtStatus.Text =
                    "Se verifica si se decripteaza fisierul...";

                if (string.IsNullOrWhiteSpace(txtKey.Text))
                {
                    throw new ArgumentException(
                        "Introdu cheia Key (hex) folosita la criptare.");
                }

                byte[] key =
                    Convert.FromHexString(txtKey.Text.Trim());

                FileCipher.Result result =
                    await FileCipher.DecryptAsync(
                        txtInput.Text,
                        txtOutput.Text,
                        key);

                // Actualizam interfata cu datele
                // citite din fisierul criptat.
                cmbAlgoritm.SelectedIndex = result.AlgorithmIndex;
                cmbMode.SelectedIndex = result.ModeIndex;
                cmbPadding.SelectedIndex = result.PaddingIndex;

                txtIV.Text = Convert.ToHexString(result.IV);

                txtStatus.Text =
                    "Decriptare reusita! Fisier: " + txtOutput.Text;
            }
            catch (FormatException)
            {
                txtStatus.Text =
                    "Cheia trebuie sa contina numai caractere hexazecimale (0-9, A-F).";
            }
            catch (CryptographicException ex)
            {
                txtStatus.Text =
                    "Decriptare esuata: " + ex.Message;
            }
            catch (Exception ex)
            {
                txtStatus.Text =
                    "Eroare la decriptare: " + ex.Message;
            }
            finally
            {
                SetWorking(false);
            }
        }

        // DEZACTIVAM BUTOANELE IN TIMPUL OPERATIEI
        private void SetWorking(bool busy)
        {
            btnBrowseInput.IsEnabled = !busy;
            btnBrowseOutput.IsEnabled = !busy;
            btnEncrypt.IsEnabled = !busy;
            btnDecrypt.IsEnabled = !busy;
        }
    }
}
