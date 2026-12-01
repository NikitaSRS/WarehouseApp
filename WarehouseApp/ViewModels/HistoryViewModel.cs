using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.ViewModels
{
    public class HistoryViewModel : ViewModelBase
    {
        private readonly EquipmentRepository _repo = new();

        public ObservableCollection<OperationHistory> Items { get; } = new();
        public ObservableCollection<string> OperationTypes { get; } = new();
        public ObservableCollection<string> Periods { get; } = new() { "Все", "Сегодня", "7 дней", "30 дней" };

        private string _selectedType = "Все";
        public string SelectedType
        {
            get => _selectedType;
            set { if (SetField(ref _selectedType, value)) ApplyFilter(); }
        }

        private string _selectedPeriod = "Все";
        public string SelectedPeriod
        {
            get => _selectedPeriod;
            set { if (SetField(ref _selectedPeriod, value)) ApplyFilter(); }
        }

        public ICommand ClearHistoryCommand { get; }

        public HistoryViewModel()
        {
            ClearHistoryCommand = new RelayCommand(_ => ClearHistory());
            Load();
        }

        private void Load()
        {
            Items.Clear();
            foreach (var h in _repo.LoadHistory().OrderByDescending(h => h.Timestamp))
                Items.Add(h);

            OperationTypes.Clear();
            OperationTypes.Add("Все");
            foreach (var t in Items.Select(i => i.OperationType).Distinct())
                OperationTypes.Add(t);
        }

        private void ApplyFilter()
        {
            var all = _repo.LoadHistory().OrderByDescending(h => h.Timestamp).AsEnumerable();

            if (SelectedType != "Все")
                all = all.Where(h => h.OperationType == SelectedType);

            all = SelectedPeriod switch
            {
                "Сегодня" => all.Where(h => h.Timestamp.Date == System.DateTime.Today),
                "7 дней" => all.Where(h => h.Timestamp >= System.DateTime.Now.AddDays(-7)),
                "30 дней" => all.Where(h => h.Timestamp >= System.DateTime.Now.AddDays(-30)),
                _ => all
            };

            Items.Clear();
            foreach (var h in all) Items.Add(h);
        }

        private void ClearHistory()
        {
            if (System.Windows.MessageBox.Show(
                "Удалить всю историю операций?", "Подтверждение",
                System.Windows.MessageBoxButton.YesNo) != System.Windows.MessageBoxResult.Yes)
                return;

            _repo.SaveHistory(new System.Collections.Generic.List<OperationHistory>());
            Load();
        }
    }
}