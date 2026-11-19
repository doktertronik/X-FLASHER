namespace XFlasher
{
    public static class ChipPresets
    {
        public static IReadOnlyList<ChipPreset> All { get; } = new[]
        {
            new ChipPreset("ESP8266", "esp8266", 0),
            new ChipPreset("ESP32", "esp32", 0x1000),
            new ChipPreset("ESP32-C2", "esp32c2", 0),
            new ChipPreset("ESP32-C3", "esp32c3", 0),
            new ChipPreset("ESP32-C5", "esp32c5", 0x2000),
            new ChipPreset("ESP32-C6", "esp32c6", 0),
            new ChipPreset("ESP32-H2", "esp32h2", 0),
            new ChipPreset("ESP32-P4", "esp32p4", 0x2000),
            new ChipPreset("ESP32-S2", "esp32s2", 0x1000),
            new ChipPreset("ESP32-S3", "esp32s3", 0),
            new ChipPreset("BW16 (RTL8720DN)", "rtl8720dn", 0),
        };
    }
}
