using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using WarehouseApp.Models;

namespace WarehouseApp.Services
{
    public class EquipmentRepository
    {
        private readonly string _dataDir;

        public EquipmentRepository()
        {
            _dataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "WarehouseApp");

            Directory.CreateDirectory(_dataDir);  // создаём, если нет
        }

        private string IssueRecordsFile => Path.Combine(_dataDir, "issues.json");

        public List<IssueRecord> LoadIssueRecords()
        {
            if (!File.Exists(IssueRecordsFile)) return new List<IssueRecord>();
            try
            {
                var json = File.ReadAllText(IssueRecordsFile);
                return JsonSerializer.Deserialize<List<IssueRecord>>(json, Options) ?? new();
            }
            catch { return new List<IssueRecord>(); }
        }

        public void SaveIssueRecords(IEnumerable<IssueRecord> records)
            => File.WriteAllText(IssueRecordsFile, JsonSerializer.Serialize(records, Options));

        private string EquipmentFile => Path.Combine(_dataDir, "equipment.json");
        private string HistoryFile => Path.Combine(_dataDir, "history.json");
        private string SettingsFile => Path.Combine(_dataDir, "settings.json");
        private readonly string _equipmentPath = "equipment.json";
        private readonly string _historyPath = "history.json";
        private readonly string _settingsPath = "settings.json";

        private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

        // ---------- Техника ----------
        public List<Equipment> Load()
        {
            if (!File.Exists(_equipmentPath)) return new List<Equipment>();
            var json = File.ReadAllText(_equipmentPath);
            return JsonSerializer.Deserialize<List<Equipment>>(json, Options) ?? new List<Equipment>();
        }

        public void Save(IEnumerable<Equipment> items)
            => File.WriteAllText(_equipmentPath, JsonSerializer.Serialize(items, Options));

        // ---------- История ----------
        public List<OperationHistory> LoadHistory()
        {
            if (!File.Exists(_historyPath)) return new List<OperationHistory>();
            var json = File.ReadAllText(_historyPath);
            return JsonSerializer.Deserialize<List<OperationHistory>>(json, Options) ?? new List<OperationHistory>();
        }

        public void SaveHistory(IEnumerable<OperationHistory> items)
            => File.WriteAllText(_historyPath, JsonSerializer.Serialize(items, Options));

        // ---------- Настройки ----------
        public AppSettings LoadSettings()
        {
            if (!File.Exists(_settingsPath)) return new AppSettings();
            var json = File.ReadAllText(_settingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, Options) ?? new AppSettings();
        }

        public void SaveSettings(AppSettings settings)
            => File.WriteAllText(_settingsPath, JsonSerializer.Serialize(settings, Options));

        // ---------- Генерация инвентарного номера ----------
        public string GenerateInventoryNumber()
        {
            var settings = LoadSettings();
            var number = $"ИНВ-{settings.NextInventoryNumber:D6}";
            settings.NextInventoryNumber++;
            SaveSettings(settings);
            return number;
        }
    }
}