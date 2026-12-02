using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using WarehouseApp.Models;
using WarehouseApp.Services;

namespace WarehouseApp.ViewModels
{
    public class IssuedViewModel : ViewModelBase
    {
        private readonly EquipmentRepository _repo = new();

        public ObservableCollection<IssuedItem> Items { get; } = new();
        public ObservableCollection<string> Employees { get; } = new();

        private string _selectedEmployee = "Все";
        public string SelectedEmployee
        {
            get => _selectedEmployee;
            set { if (SetField(ref _selectedEmployee, value)) ApplyFilter(); }
        }

        public ICommand RefreshCommand { get; }

        public IssuedViewModel()
        {
            RefreshCommand = new RelayCommand(_ => Load());
            Load();
        }

        public void Load()
        {
            var equipment = _repo.Load();
            var records = _repo.LoadIssueRecords();

            var all = (from r in records
                       where r.ReturnedDate == null
                       join e in equipment on r.EquipmentId equals e.Id
                       select new IssuedItem
                       {
                           Employee = r.Employee,
                           QuantityIssued = r.Quantity,
                           IssuedDate = r.IssuedDate,
                           InventoryNumber = e.InventoryNumber,
                           Name = e.Name,
                           Category = e.Category
                       })
                       .OrderByDescending(i => i.IssuedDate)
                       .ToList();

            Employees.Clear();
            Employees.Add("Все");
            foreach (var emp in all.Select(i => i.Employee).Distinct().OrderBy(e => e))
                Employees.Add(emp);

            _allItems = all;
            ApplyFilter();
        }

        private List<IssuedItem> _allItems = new();

        private void ApplyFilter()
        {
            Items.Clear();
            var filtered = SelectedEmployee == "Все"
                ? _allItems
                : _allItems.Where(i => i.Employee == SelectedEmployee);

            foreach (var item in filtered)
                Items.Add(item);
        }
    }



    // DTO для отображения
    public class IssuedItem
    {
        public Equipment Equipment { get; set; } = null!;
        public string Employee { get; set; } = string.Empty;
        public int QuantityIssued { get; set; }
        public DateTime? IssuedDate { get; set; }
        public string InventoryNumber { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
    }
}
