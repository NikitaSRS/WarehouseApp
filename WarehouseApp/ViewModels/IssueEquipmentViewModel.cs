using System;
using System.Windows;
using System.Windows.Input;
using WarehouseApp.Models;

namespace WarehouseApp.ViewModels
{
    public class IssueEquipmentViewModel : ViewModelBase
    {
        public Equipment Equipment { get; }

        private string _issuedTo = string.Empty;
        public string IssuedTo
        {
            get => _issuedTo;
            set => SetField(ref _issuedTo, value);
        }

        private DateTime _issuedDate = DateTime.Today;
        public DateTime IssuedDate
        {
            get => _issuedDate;
            set => SetField(ref _issuedDate, value);
        }

        public ICommand ConfirmCommand { get; }
        public ICommand CancelCommand { get; }

        public Action? SaveAction { get; set; }
        public Action? CancelAction { get; set; }

        public IssueEquipmentViewModel(Equipment equipment)
        {
            Equipment = equipment;
            ConfirmCommand = new RelayCommand(_ => Confirm());
            CancelCommand = new RelayCommand(_ => CancelAction?.Invoke());
        }

        private void Confirm()
        {
            if (string.IsNullOrWhiteSpace(IssuedTo))
            {
                MessageBox.Show("Укажите, кому выдается техника.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            SaveAction?.Invoke();
        }
    }
}