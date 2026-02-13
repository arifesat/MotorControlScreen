namespace MotorControlScreen.Models
{
    /// <summary>
    /// Motor kontrol komut tipleri
    /// </summary>
    public enum CommandType
    {
        /// <summary>
        /// Engine komutu - Motor enable/disable işlemleri için
        /// Format: Engine:{motorIndex}{state}
        /// Örnek: <Engine:01> (Motor 0 aktif), <Engine:00> (Motor 0 pasif)
        /// </summary>
        ENABLE,

        /// <summary>
        /// Motor komutu - Motor hareket işlemleri için
        /// Format: Motor:{motorIndex}{direction}{steps}
        /// Örnek: <Motor:0012345> (Motor 0, yön 0, 12345 adım)
        /// </summary>
        MOTOR,
        STEP_DELAY
    }

    /// <summary>
    /// Komut oluşturucu yardımcı sınıfı
    /// </summary>
    public static class CommandBuilder
    {
        /// <summary>
        /// Komut tipine göre formatlı komut oluşturur
        /// </summary>
        /// <param name="commandType">Komut tipi (Engine veya Motor)</param>
        /// <param name="parameters">Komut parametreleri</param>
        /// <returns>Sarılmış komut string'i (örn: <Engine:01>)</returns>
        public static string Build(CommandType commandType, string parameters)
        {
            string commandName = commandType.ToString();
            return $"<{commandName}:{parameters}>";
        }

        /// <summary>
        /// Motor aktifleştirme komutu oluşturur
        /// </summary>
        /// <param name="motorIndex">Motor indeksi (0, 1, 2, ...)</param>
        /// <returns>Örnek: <Engine:01></returns>
        public static string BuildEnableCommand(int motorIndex)
        {
            return Build(CommandType.ENABLE, $"{motorIndex},1");
        }

        /// <summary>
        /// Motor deaktifleştirme komutu oluşturur
        /// </summary>
        /// <param name="motorIndex">Motor indeksi (0, 1, 2, ...)</param>
        /// <returns>Örnek: <Engine:00></returns>
        public static string BuildDisableCommand(int motorIndex)
        {
            return Build(CommandType.ENABLE, $"{motorIndex},0");
        }

        /// <summary>
        /// Motor hareket komutu oluşturur
        /// </summary>
        /// <param name="motorIndex">Motor indeksi (0, 1, 2, ...)</param>
        /// <param name="direction">Yön (0 veya 1)</param>
        /// <param name="steps">Adım sayısı</param>
        /// <returns>Örnek: <Motor:0012345></returns>
        public static string BuildMotorCommand(int motorIndex, int direction, int steps)
        {
            return Build(CommandType.MOTOR, $"{motorIndex},{direction},{steps:D5}");
        }

        /// <summary>
        /// Set step delay command
        /// </summary>
        /// <param name="stepDelay"/>
        /// <returns>Örnek: <STEP_DELAY:00000></returns>
        public static string BuildStepDelayCommand(int stepDelay)
        {
            return Build(CommandType.STEP_DELAY, $"{stepDelay:D5}");
        }
    }
}
