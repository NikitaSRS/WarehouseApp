using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using WarehouseApp.Models;
using WarehouseApp.Services;
using WarehouseApp.Views;

namespace WarehouseApp.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly EquipmentRepository _repo = new();
        private string _searchText = string.Empty;
        private string _selectedCategory = "Все";
        public HistoryViewModel HistoryVM { get; } = new();
        public ICommand FocusSearchCommand { get; }

        public ObservableCollection<Equipment> Equipment { get; } = new();
        public ObservableCollection<Equipment> FilteredEquipment { get; } = new();
        public ObservableCollection<string> Categories { get; } = new();

        public string SearchText
        {
            get => _searchText;
            set { if (SetField(ref _searchText, value)) ApplyFilter(); }
        }

        public string SelectedCategory
        {
            get => _selectedCategory;
            set { if (SetField(ref _selectedCategory, value)) ApplyFilter(); }
        }

        private Equipment? _selectedItem;
        public Equipment? SelectedItem
        {
            get => _selectedItem;
            set => SetField(ref _selectedItem, value);
        }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand RefreshCommand { get; }

        public MainViewModel()
        {
            AddCommand = new RelayCommand(_ => Add());
            EditCommand = new RelayCommand(_ => Edit(), _ => SelectedItem != null);
            DeleteCommand = new RelayCommand(_ => Delete(), _ => SelectedItem != null);
            RefreshCommand = new RelayCommand(_ => LoadData());
            FocusSearchCommand = new RelayCommand(_ => FocusSearchRequested?.Invoke());


        LoadData();
        }

        public event Action? FocusSearchRequested;

        private void LoadData()
        {
            Equipment.Clear();
            foreach (var item in _repo.Load())
                Equipment.Add(item);

            UpdateCategories();
            ApplyFilter();
        }

        private void UpdateCategories()
        {
            var current = SelectedCategory;
            Categories.Clear();
            Categories.Add("Все");
            foreach (var c in Equipment.Select(e => e.Category).Distinct().OrderBy(c => c))
                Categories.Add(c);

            SelectedCategory = Categories.Contains(current) ? current : "Все";
        }

        private void ApplyFilter()
        {
            var query = Equipment.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var s = SearchText.ToLower();
                query = query.Where(e =>
                    e.Name.ToLower().Contains(s) ||
                    e.SerialNumber.ToLower().Contains(s) ||
                    e.InventoryNumber.ToLower().Contains(s));
            }

            if (SelectedCategory != "Все")
                query = query.Where(e => e.Category == SelectedCategory);

            FilteredEquipment.Clear();
            foreach (var item in query)
                FilteredEquipment.Add(item);
        }

        private void Add()
        {
            var newItem = new Equipment
            {
                InventoryNumber = _repo.GenerateInventoryNumber()  // авто-номер!
            };
            var editorVm = new EquipmentEditorViewModel(newItem);
            var window = new EquipmentEditorWindow { DataContext = editorVm, Owner = Application.Current.MainWindow };
            if (window.ShowDialog() == true)
            {
                Equipment.Add(editorVm.Equipment);
                Save();
                UpdateCategories();
                ApplyFilter();

                LogOperation("Приход", editorVm.Equipment,
                    $"Добавлено: {editorVm.Equipment.Quantity} шт., место: {editorVm.Equipment.Location}");
            }
        }

        private void Edit()
        {
            var oldStatus = SelectedItem.Status;
            if (SelectedItem == null) return;

            // Копия, чтобы изменения не применялись при отмене
            var copy = new Equipment
            {
                Id = SelectedItem.Id,
                Name = SelectedItem.Name,
                Category = SelectedItem.Category,
                SerialNumber = SelectedItem.SerialNumber,
                InventoryNumber = SelectedItem.InventoryNumber,
                Quantity = SelectedItem.Quantity,
                Price = SelectedItem.Price,
                Location = SelectedItem.Location,
                ArrivalDate = SelectedItem.ArrivalDate,
                Status = SelectedItem.Status
            };

            var oldLocation = SelectedItem.Location;
            var oldQty = SelectedItem.Quantity;

            var editorVm = new EquipmentEditorViewModel(copy);
            var window = new EquipmentEditorWindow { DataContext = editorVm, Owner = Application.Current.MainWindow };
            if (window.ShowDialog() != true) return;

            // ↓↓ Вот эта строка у вас потерялась ↓↓
            var index = Equipment.IndexOf(SelectedItem);
            if (index < 0) return;

            Equipment[index] = editorVm.Equipment;
            Save();
            UpdateCategories();
            ApplyFilter();

            // Логирование
            if (oldLocation != editorVm.Equipment.Location)
                LogOperation("Перемещение", editorVm.Equipment,
                    $"{oldLocation} → {editorVm.Equipment.Location}");

            if (oldQty != editorVm.Equipment.Quantity)
                LogOperation("Редактирование", editorVm.Equipment,
                    $"Количество: {oldQty} → {editorVm.Equipment.Quantity}");

            if (oldLocation == editorVm.Equipment.Location && oldQty == editorVm.Equipment.Quantity)
                LogOperation("Редактирование", editorVm.Equipment, "Изменены реквизиты");
            if (editorVm.Equipment.Status == "Выдан")
            {
                var dateStr = editorVm.Equipment.IssuedDate?.ToString("dd.MM.yyyy") ?? "—";
                LogOperation("Расход", editorVm.Equipment,
                    $"Выдано: {editorVm.Equipment.IssuedTo}, дата: {dateStr}");
            }
            if (editorVm.Equipment.Status == "Выдан")
            {
                LogOperation("Расход", editorVm.Equipment,
                    $"Выдано: {editorVm.Equipment.IssuedTo}");
            }
            else if (oldStatus == "Выдан" && editorVm.Equipment.Status != "Выдан")
            {
                LogOperation("Приход", editorVm.Equipment, "Возвращено на склад");
            }
        }

        private void Delete()
        {
            if (SelectedItem == null) return;
            if (MessageBox.Show($"Удалить «{SelectedItem.Name}»?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            LogOperation("Удаление", SelectedItem, $"Удалено: {SelectedItem.Quantity} шт.");
            Equipment.Remove(SelectedItem);
            Save();
            UpdateCategories();
            ApplyFilter();
        }

        private void LogOperation(string type, Equipment eq, string details)
        {
            var history = _repo.LoadHistory();
            history.Add(new OperationHistory
            {
                OperationType = type,
                EquipmentName = eq.Name,
                InventoryNumber = eq.InventoryNumber,
                Quantity = eq.Quantity,
                Details = details
            });
            _repo.SaveHistory(history);
        }

        private void Save() => _repo.Save(Equipment);
    }
}