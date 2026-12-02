using System;
using System.Windows;
using System.Windows.Input;
using WarehouseApp.Models;

namespace WarehouseApp.ViewModels
{
    public class ReturnEquipmentViewModel : ViewModelBase
    {
        public Equipment Equipment { get; }

        private int _returnQuantity = 1;
        public int ReturnQuantity
        {
            get => _returnQuantity;
            set => SetField(ref _returnQuantity, value);
        }

        // Максимум, который можно вернуть — сколько сейчас выдано
        public int MaxReturn => Equipment.IssuedQuantity;

        public ICommand ConfirmCommand { get; }
        public ICommand CancelCommand { get; }

        public Action? SaveAction { get; set; }
        public Action? CancelAction { get; set; }

        public ReturnEquipmentViewModel(Equipment equipment)
        {
            Equipment = equipment;
            ConfirmCommand = new RelayCommand(_ => Confirm());
            CancelCommand = new RelayCommand(_ => CancelAction?.Invoke());
        }

        private void Confirm()
        {
            if (ReturnQuantity <= 0)
            {
                MessageBox.Show("Количество должно быть больше 0.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (ReturnQuantity > MaxReturn)
            {
                MessageBox.Show($"Нельзя вернуть больше {MaxReturn} шт.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            SaveAction?.Invoke();
        }
    }
}