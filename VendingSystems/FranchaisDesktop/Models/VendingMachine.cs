// Models/VendingMachine.cs
using System;

namespace FranchaisDesktop.Models
{
    public class VendingMachine
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Model { get; set; }
        public string Location { get; set; }
        public string SerialNumber { get; set; }
        public string InventoryNumber { get; set; }
        public string Manufacturer { get; set; }
        public DateTime ManufactureDate { get; set; }
        public DateTime CommissioningDate { get; set; }
        public DateTime LastVerificationDate { get; set; }
        public int VerificationIntervalMonths { get; set; }
        public DateTime NextVerificationDate => LastVerificationDate.AddMonths(VerificationIntervalMonths);
        public int ResourceHours { get; set; }
        public DateTime NextMaintenanceDate { get; set; }
        public int ServiceTimeHours { get; set; }
        public MachineStatus Status { get; set; }
        public string ProductionCountry { get; set; }
        public DateTime InventoryDate { get; set; }
        public string LastVerifiedBy { get; set; }
        public int FranchiseeId { get; set; }
        public int ModemId { get; set; } = -1; // -1 после отвязки
    }

    public enum MachineStatus
    {
        Working,
        Broken,
        InRepair
    }
}