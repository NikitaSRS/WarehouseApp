using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using WarehouseApp.Models;

namespace WarehouseApp.ViewModels
{
    public class ReturnEquipmentViewModel : ViewModelBase
    {
        public Equipment Equipment { get; }
        public ObservableCollection<IssueRecord> Records { get; } = new();

        private IssueRecord? _selectedRecord;
        public IssueRecord? SelectedRecord
        {
            get => _selectedRecord;
            set
            {
                if (SetField(ref _selectedRecord, value))
                {
                    OnPropertyChanged(nameof(MaxReturn));
                    ReturnQuantity = 1;
                }
            }
        }

        private int _returnQuantity = 1;
        public int ReturnQuantity
        {
            get => _returnQuantity;
            set => SetField(ref _returnQuantity, value);
        }

        public int MaxReturn => SelectedRecord?.Quantity ?? 0;

        public ICommand ConfirmCommand { get; }
        public ICommand CancelCommand { get; }
        public Action? SaveAction { get; set; }
        public Action? CancelAction { get; set; }

        public ReturnEquipmentViewModel(Equipment equipment, List<IssueRecord> allRecords)
        {
            Equipment = equipment;

            var active = allRecords
                .Where(r => r.EquipmentId == equipment.Id && r.ReturnedDate == null)
                .OrderByDescending(r => r.IssuedDate)
                .ToList();

            foreach (var r in active) Records.Add(r);

            if (Records.Count > 0)
                SelectedRecord = Records[0];

            ConfirmCommand = new RelayCommand(_ => Confirm());
            CancelCommand = new RelayCommand(_ => CancelAction?.Invoke());
        }

        private void Confirm()
        {
            if (SelectedRecord == null)
            {
                MessageBox.Show("Выберите выдачу для возврата.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (ReturnQuantity <= 0 || ReturnQuantity > MaxReturn)
            {
                MessageBox.Show($"Количество должно быть от 1 до {MaxReturn}.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            SaveAction?.Invoke();
        }
    }
}