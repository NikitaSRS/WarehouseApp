using System;
using System.Text.Json.Serialization;

namespace WarehouseApp.Models
{
    public class Equipment
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string InventoryNumber { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;
        public decimal Price { get; set; }
        public string Location { get; set; } = string.Empty;
        public DateTime ArrivalDate { get; set; } = DateTime.Now;
        public string Status { get; set; } = "На складе";

        // Эти поля вычисляются динамически и НЕ сохраняются в JSON
        [JsonIgnore]
        public int IssuedQuantity { get; set; }

        [JsonIgnore]
        public int AvailableQuantity => Quantity - IssuedQuantity;
    }
}
