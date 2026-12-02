using System;

namespace WarehouseApp.Models
{
    public class IssueRecord
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid EquipmentId { get; set; }
        public string Employee { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public DateTime IssuedDate { get; set; } = DateTime.Today;
        public DateTime? ReturnedDate { get; set; } // null — ещё не возвращено
        [System.Text.Json.Serialization.JsonIgnore]
        public string DisplayText =>
        $"{Employee} — {Quantity} шт. от {IssuedDate:dd.MM.yyyy}";
    }

}
