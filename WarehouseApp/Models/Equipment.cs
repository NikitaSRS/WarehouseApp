using System;

namespace WarehouseApp.Models
{
    public class Equipment
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty; // Ноутбук, Монитор, Принтер...
        public string InventoryNumber { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;
        public decimal Price { get; set; }
        public string Location { get; set; } = string.Empty; // Стеллаж A-3
        public DateTime ArrivalDate { get; set; } = DateTime.Now;
        public string Status { get; set; } = "На складе"; // На складе, Выдан, В ремонте
        public string IssuedTo { get; set; } = string.Empty;
        public DateTime? IssuedDate { get; set; }  // дата выдачи (null, если не выдано)
        public int IssuedQuantity { get; set; } = 0; // сколько выдано (не на складе)
        public int AvailableQuantity => Quantity - IssuedQuantity;
        public string DisplayStatus
        {
            get
            {
                if (IssuedQuantity <= 0) return Status;
                if (AvailableQuantity <= 0) return "Выдан полностью";
                return $"Частично выдан ({IssuedQuantity})";
            }
        }
    }
}
