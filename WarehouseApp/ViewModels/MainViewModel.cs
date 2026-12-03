using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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
        private List<IssueRecord> _issueRecords = new();

        private string _searchText = string.Empty;
        private string _selectedCategory = "Все";

        public ObservableCollection<Equipment> Equipment { get; } = new();
        public ObservableCollection<Equipment> FilteredEquipment { get; } = new();
        public ObservableCollection<string> Categories { get; } = new();

        // Вкладка "Выданное"
        public IssuedViewModel IssuedVM { get; } = new();
        public HistoryViewModel HistoryVM { get; } = new();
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
        public ICommand FocusSearchCommand { get; }
        public ICommand IssueCommand { get; }
        public ICommand ReturnCommand { get; }

        public event Action? FocusSearchRequested;

        public MainViewModel()
        {
            AddCommand = new RelayCommand(_ => Add());
            EditCommand = new RelayCommand(_ => Edit());
            DeleteCommand = new RelayCommand(_ => Delete());
            RefreshCommand = new RelayCommand(_ => LoadData());
            FocusSearchCommand = new RelayCommand(_ => FocusSearchRequested?.Invoke());
            IssueCommand = new RelayCommand(_ => Issue());
            ReturnCommand = new RelayCommand(_ => Return());

            LoadData();
        }

        private void LoadData()
        {
            Equipment.Clear();
            _issueRecords = _repo.LoadIssueRecords();

            foreach (var item in _repo.Load())
            {
                // Считаем выданное количество
                item.IssuedQuantity = _issueRecords
                    .Where(r => r.EquipmentId == item.Id && r.ReturnedDate == null)
                    .Sum(r => r.Quantity);

                Equipment.Add(item);
            }

            UpdateCategories();
            ApplyFilter();
            IssuedVM.Load();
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
            var previouslySelected = SelectedItem;
            var query = Equipment.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var s = SearchText.ToLower();
                query = query.Where(e =>
                    e.Name.ToLower().Contains(s) ||
                    e.InventoryNumber.ToLower().Contains(s));
            }

            if (SelectedCategory != "Все")
                query = query.Where(e => e.Category == SelectedCategory);

            FilteredEquipment.Clear();
            foreach (var item in query)
                FilteredEquipment.Add(item);

            if (previouslySelected != null && FilteredEquipment.Contains(previouslySelected))
                SelectedItem = previouslySelected;
            else
                SelectedItem = null;
        }

        private void Add()
        {
            var newItem = new Equipment
            {
                InventoryNumber = _repo.GenerateInventoryNumber()
            };
            var editorVm = new EquipmentEditorViewModel(newItem);
            var window = new EquipmentEditorWindow { DataContext = editorVm, Owner = Application.Current.MainWindow };

            if (window.ShowDialog() == true)
            {
                Equipment.Add(editorVm.Equipment);
                Save();
                UpdateCategories();
                ApplyFilter();
                IssuedVM.Load();

                LogOperation("Приход", editorVm.Equipment,
                    $"Добавлено: {editorVm.Equipment.Quantity} шт., место: {editorVm.Equipment.Location}");
            }
        }

        private void Edit()
        {
            if (SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите запись в таблице.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var copy = new Equipment
            {
                Id = SelectedItem.Id,
                Name = SelectedItem.Name,
                Category = SelectedItem.Category,
                InventoryNumber = SelectedItem.InventoryNumber,
                Quantity = SelectedItem.Quantity,
                Price = SelectedItem.Price,
                Location = SelectedItem.Location,
                ArrivalDate = SelectedItem.ArrivalDate,
                Status = SelectedItem.Status
            };

            var oldLocation = SelectedItem.Location;
            var oldQty = SelectedItem.Quantity;
            var oldStatus = SelectedItem.Status;

            var editorVm = new EquipmentEditorViewModel(copy);
            var window = new EquipmentEditorWindow { DataContext = editorVm, Owner = Application.Current.MainWindow };

            if (window.ShowDialog() != true) return;

            var index = Equipment.IndexOf(SelectedItem);
            if (index < 0) return;

            // Восстанавливаем вычисляемое поле
            editorVm.Equipment.IssuedQuantity = SelectedItem.IssuedQuantity;
            Equipment[index] = editorVm.Equipment;

            Save();
            UpdateCategories();
            ApplyFilter();
            IssuedVM.Load();

            // Логирование
            if (oldLocation != editorVm.Equipment.Location)
                LogOperation("Перемещение", editorVm.Equipment,
                    $"{oldLocation} → {editorVm.Equipment.Location}");

            if (oldQty != editorVm.Equipment.Quantity)
                LogOperation("Редактирование", editorVm.Equipment,
                    $"Количество: {oldQty} → {editorVm.Equipment.Quantity}");

            if (oldStatus != editorVm.Equipment.Status)
                LogOperation("Редактирование", editorVm.Equipment,
                    $"Статус: {oldStatus} → {editorVm.Equipment.Status}");
        }

        private void Delete()
        {
            if (SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите запись в таблице.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show($"Удалить «{SelectedItem.Name}»?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            LogOperation("Удаление", SelectedItem, $"Удалено: {SelectedItem.Quantity} шт.");
            Equipment.Remove(SelectedItem);
            SelectedItem = null;
            Save();
            UpdateCategories();
            ApplyFilter();
            IssuedVM.Load();
        }

        private void Issue()
        {
            if (SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите запись в таблице.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (SelectedItem.AvailableQuantity <= 0)
            {
                MessageBox.Show("На складе нет доступных единиц для выдачи.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var vm = new IssueEquipmentViewModel(SelectedItem);
            var window = new IssueEquipmentWindow { DataContext = vm, Owner = Application.Current.MainWindow };
            if (window.ShowDialog() != true) return;

            var record = new IssueRecord
            {
                EquipmentId = SelectedItem.Id,
                Employee = vm.IssuedTo,
                Quantity = 1,
                IssuedDate = vm.IssuedDate
            };

            _issueRecords.Add(record);
            _repo.SaveIssueRecords(_issueRecords);

            ReloadIssuedCounts();

            if (SelectedItem.AvailableQuantity == 0)
                SelectedItem.Status = "Выдан";

            Save();
            ApplyFilter();
            IssuedVM.Load();

            LogOperation("Расход", SelectedItem,
                $"Выдано 1 шт.: {vm.IssuedTo}, дата: {vm.IssuedDate:dd.MM.yyyy} (остаток: {SelectedItem.AvailableQuantity})");
        }

        private void Return()
        {
            if (SelectedItem == null)
            {
                MessageBox.Show("Сначала выберите запись в таблице.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (SelectedItem.IssuedQuantity <= 0)
            {
                MessageBox.Show("По этой позиции ничего не выдано.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var vm = new ReturnEquipmentViewModel(SelectedItem, _issueRecords);
            var window = new ReturnEquipmentWindow { DataContext = vm, Owner = Application.Current.MainWindow };
            if (window.ShowDialog() != true) return;

            var selectedRecord = vm.SelectedRecord;
            if (selectedRecord == null) return;

            var returned = vm.ReturnQuantity;

            if (returned >= selectedRecord.Quantity)
            {
                selectedRecord.ReturnedDate = DateTime.Today;
            }
            else
            {
                selectedRecord.Quantity -= returned;
            }

            _repo.SaveIssueRecords(_issueRecords);
            ReloadIssuedCounts();

            if (SelectedItem.AvailableQuantity == SelectedItem.Quantity)
                SelectedItem.Status = "На складе";

            Save();
            ApplyFilter();
            IssuedVM.Load();

            LogOperation("Приход", SelectedItem,
                $"Возвращено {returned} шт. от {selectedRecord.Employee} (остаток: {SelectedItem.AvailableQuantity})");
        }

        private void ReloadIssuedCounts()
        {
            foreach (var eq in Equipment)
            {
                eq.IssuedQuantity = _issueRecords
                    .Where(r => r.EquipmentId == eq.Id && r.ReturnedDate == null)
                    .Sum(r => r.Quantity);
            }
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