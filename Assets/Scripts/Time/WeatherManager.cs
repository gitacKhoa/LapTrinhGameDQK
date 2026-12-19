using System;
using UnityEngine;

namespace Core
{
    public enum WeatherType { Sunny, Rainy }

    [Serializable]
    public sealed class WeatherManager
    {
        [SerializeField, Range(0f, 1f)] private float rainChance = 0.3f;
        private readonly System.Random random = new();

        public WeatherType Current { get; private set; }
        public event Action<WeatherType> OnWeatherChanged;

        internal void RollDay() =>
            Apply(random.NextDouble() < rainChance ? WeatherType.Rainy : WeatherType.Sunny);

        internal void Apply(WeatherType weather)
        {
            Current = weather;
            // Hai ngày mưa liên tiếp vẫn cần tưới lại sau khi cây tăng trưởng.
            OnWeatherChanged?.Invoke(weather);
        }
    }
}
