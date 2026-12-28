using biblioteca.Model;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace biblioteca.Services
{
    public class SettingsService
    {
        private readonly object _settingLock = new();
        private static string pathData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        private static string pathFolder = Path.Combine(pathData, "Biblioteca Azul");
        private static string pathFolderSetting = Path.Combine(pathFolder, "Settings");
        private static string pathArquivo = Path.Combine(pathFolderSetting, "settings.json");

        public Settings LoadSettings()
        {
            if (!File.Exists(pathArquivo)) {
                Settings settings = new Settings();
                return settings;
            }
            try {
                string TextJson = File.ReadAllText(pathArquivo);
                return JsonSerializer.Deserialize<Settings>(TextJson) ?? new Settings();
            }
            catch (JsonException) {
                Settings newSetting = new Settings();
                return newSetting;
            }
        }

        public void UpdateSetting(Action<Settings> alteracao)
        {
            ArgumentNullException.ThrowIfNull(alteracao);

            lock (_settingLock) {
                Settings setting = LoadSettings();
                alteracao(setting);
                SaveSettings(setting);
            }
        }

        public void SaveSettings(Settings config)
        {
            ArgumentNullException.ThrowIfNull(config);

            lock (_settingLock) {
                try {
                    string textJson = JsonSerializer.Serialize(config);
                    Directory.CreateDirectory(pathFolderSetting);

                    string pathTemp = pathArquivo + ".tmp";
                    File.WriteAllText(pathTemp, textJson);

                    if (File.Exists(pathArquivo))
                        File.Replace(pathTemp, pathArquivo, null);
                    else
                        File.Move(pathTemp, pathArquivo);
                }
                catch (Exception ex) {
                    Debug.WriteLine($"Erro ao guardar configuração: {ex}");
                }
            }
        }
    }
}