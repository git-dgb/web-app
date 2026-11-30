using System.ComponentModel.DataAnnotations;

namespace UnbelievableWebApp.Models
{
    public class IpCalculatorViewModel
    {
        [Required(ErrorMessage = "Введите IPv4-адрес.")]
        [Display(Name = "IPv4-адрес")]
        public string IpAddress { get; set; } = "192.168.77.15";

        [Range(0, 32, ErrorMessage = "Префикс должен находиться в диапазоне от 0 до 32.")]
        [Display(Name = "Префикс CIDR")]
        public int PrefixLength { get; set; } = 24;

        public Ipv4CalculationResult? Result { get; set; }
    }

    public class Ipv4CalculationResult
    {
        public string IpAddress { get; set; } = "";
        public int PrefixLength { get; set; }

        public string SubnetMask { get; set; } = "";
        public string NetworkAddress { get; set; } = "";
        public string BroadcastAddress { get; set; } = "";

        public string FirstHost { get; set; } = "";
        public string LastHost { get; set; } = "";

        public ulong TotalAddresses { get; set; }
        public ulong UsableAddresses { get; set; }

        public bool IsPointToPoint { get; set; }
        public bool IsSingleAddress { get; set; }
    }
}
