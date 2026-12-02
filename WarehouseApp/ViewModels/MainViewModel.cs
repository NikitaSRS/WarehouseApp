using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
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
        public IssuedViewModel IssuedVM { get; } = new();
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
            IssueCommand = new RelayCommand(_ => Issue(), _ => SelectedItem != null && SelectedItem.AvailableQuantity > 0);
            ReturnCommand = new RelayCommand(_ => Return());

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
        public ICommand IssueCommand { get; }

        // В конструкторе:

        private void Issue()
        {

            if (SelectedItem == null) return;
            if (SelectedItem.AvailableQuantity <= 0)
            {
                MessageBox.Show("На складе нет доступных единиц для выдачи.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var editorVm = new IssueEquipmentViewModel(SelectedItem);
            var window = new IssueEquipmentWindow { DataContext = editorVm, Owner = Application.Current.MainWindow };
            if (window.ShowDialog() != true) return;

            // Списываем одну единицу
            SelectedItem.IssuedQuantity++;
            SelectedItem.IssuedTo = editorVm.IssuedTo;
            SelectedItem.IssuedDate = editorVm.IssuedDate;

            // Если выдали все единицы — меняем статус
            if (SelectedItem.AvailableQuantity == 0)
                SelectedItem.Status = "Выдан";

            Save();
            ApplyFilter();
            IssuedVM.Load();  // ← обновляем вкладку "Выданное"
            LogOperation("Расход", SelectedItem,
                $"Выдано 1 шт.: {editorVm.IssuedTo}, дата: {editorVm.IssuedDate:dd.MM.yyyy} (остаток: {SelectedItem.AvailableQuantity})");
            
        }
        private void ApplyFilter()
        {
            // Запоминаем, что было выбрано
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

            // Восстанавливаем выделение, если объект ещё в фильтре
            if (previouslySelected != null && FilteredEquipment.Contains(previouslySelected))
                SelectedItem = previouslySelected;
            else
                SelectedItem = null; // чтобы UI точно знал
        }
        public ICommand ReturnCommand { get; }

        // В конструкторе:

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

            var vm = new ReturnEquipmentViewModel(SelectedItem);
            var window = new ReturnEquipmentWindow { DataContext = vm, Owner = Application.Current.MainWindow };
            if (window.ShowDialog() != true) return;

            var returned = vm.ReturnQuantity;
            SelectedItem.IssuedQuantity -= returned;

            // Если вернули всё — очищаем поля выдачи
            if (SelectedItem.IssuedQuantity <= 0)
            {
                SelectedItem.IssuedQuantity = 0;
                SelectedItem.IssuedTo = string.Empty;
                SelectedItem.IssuedDate = null;
                SelectedItem.Status = "На складе";
            }

            Save();
            ApplyFilter();
            IssuedVM.Load();  // ← обновляем вкладку "Выданное"

            LogOperation("Приход", SelectedItem,
                $"Возвращено {returned} шт. от {vm.Equipment.IssuedTo} (остаток на складе: {SelectedItem.AvailableQuantity})");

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
            IssuedVM.Load();  // ← обновляем вкладку "Выданное"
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