using System;

namespace WarehouseApp.Models
{
    public enum OperationType
    {
        Приход,      // добавление
        Расход,      // списание / выдача
        Перемещение, // смена места хранения
        Редактирование,
        Удаление
    }

    public class OperationHistory
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string OperationType { get; set; } = string.Empty;
        public string EquipmentName { get; set; } = string.Empty;
        public string InventoryNumber { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string Details { get; set; } = string.Empty;
    }
}
