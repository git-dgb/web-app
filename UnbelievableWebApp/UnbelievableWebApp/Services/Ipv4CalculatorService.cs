using System.Net;
using UnbelievableWebApp.Models;

namespace UnbelievableWebApp.Services
{
    public static class Ipv4CalculatorService
    {
        public static bool TryCalculate(
            string ipAddress,
            int prefixLength,
            out Ipv4CalculationResult? result,
            out string error)
        {
            result = null;
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(ipAddress))
            {
                error = "Введите IPv4-адрес.";
                return false;
            }

            if (!IPAddress.TryParse(ipAddress.Trim(), out IPAddress? parsedAddress)
                || parsedAddress.AddressFamily !=
                System.Net.Sockets.AddressFamily.InterNetwork)
            {
                error = "Указан некорректный IPv4-адрес.";
                return false;
            }

            if (prefixLength < 0 || prefixLength > 32)
            {
                error = "Префикс CIDR должен быть от 0 до 32.";
                return false;
            }

            byte[] bytes = parsedAddress.GetAddressBytes();

            uint ip =
                ((uint)bytes[0] << 24) |
                ((uint)bytes[1] << 16) |
                ((uint)bytes[2] << 8) |
                bytes[3];

            uint mask = prefixLength == 0
                ? 0u
                : uint.MaxValue << (32 - prefixLength);

            uint network = ip & mask;
            uint broadcast = network | ~mask;

            ulong totalAddresses = 1UL << (32 - prefixLength);

            ulong usableAddresses;
            uint firstHost;
            uint lastHost;

            bool isPointToPoint = prefixLength == 31;
            bool isSingleAddress = prefixLength == 32;

            if (isPointToPoint)
            {
                // В подсети /31 оба адреса могут использоваться
                // в соответствии с RFC 3021.
                firstHost = network;
                lastHost = broadcast;
                usableAddresses = 2;
            }
            else if (isSingleAddress)
            {
                // Подсеть /32 содержит один адрес.
                firstHost = network;
                lastHost = network;
                usableAddresses = 1;
            }
            else
            {
                // Для обычных подсетей исключаем
                // адрес сети и Broadcast.
                firstHost = network + 1;
                lastHost = broadcast - 1;
                usableAddresses = totalAddresses - 2;
            }

            result = new Ipv4CalculationResult
            {
                IpAddress = parsedAddress.ToString(),
                PrefixLength = prefixLength,

                SubnetMask = UIntToIp(mask),
                NetworkAddress = UIntToIp(network),
                BroadcastAddress = UIntToIp(broadcast),

                FirstHost = UIntToIp(firstHost),
                LastHost = UIntToIp(lastHost),

                TotalAddresses = totalAddresses,
                UsableAddresses = usableAddresses,

                IsPointToPoint = isPointToPoint,
                IsSingleAddress = isSingleAddress
            };

            return true;
        }

        private static string UIntToIp(uint address)
        {
            return string.Join(".",
                (address >> 24) & 255,
                (address >> 16) & 255,
                (address >> 8) & 255,
                address & 255);
        }
    }
}
