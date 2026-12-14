//  Distant Lands 2025
//  COZY: Stylized Weather 3
//  All code included in this file is protected under the Unity Asset Store Eula

using UnityEngine;
using UnityEngine.Serialization;




namespace DistantLands.Cozy.Data
{

    [System.Serializable]
    [CreateAssetMenu(menuName = "Distant Lands/Cozy/Weather Profile", order = 361)]
    public class WeatherProfile : ScriptableObject
    {

        [Tooltip("设置此天气最短持续多久，使用游戏内时间。")]
        [FormerlySerializedAs("minWeatherTime")]
        [MeridiemTime]
        public float minTime = 0.25f;
        public float minWeatherTime => minTime;
        [Tooltip("设置此天气最长持续多久，使用游戏内时间。")]
        [FormerlySerializedAs("maxWeatherTime")]
        [MeridiemTime]
        public float maxTime = 0.35f;
        public float maxWeatherTime => maxTime;
        public WeightedRandomChance chance;
        [HideTitle]
        [Tooltip("限制此天气结束后能够接续出现的天气类型。")]
        public WeatherProfile[] forecastNext;
        public enum ForecastModifierMethod { [UnityEngine.InspectorName("允许接续的天气")] forecastNext, DontForecastNext, forecastAnyProfileNext }
        public ForecastModifierMethod forecastModifierMethod = ForecastModifierMethod.forecastAnyProfileNext;

        [FX]
        public FXProfile[] FX;

        public float GetChance(CozyWeather weather, float inTime) => chance.GetChance(weather, inTime);
        public float GetChance(CozyWeather weather) => chance.GetChance(weather);
        public void SetWeatherWeight(float weightVal)
        {
            foreach (FXProfile fx in FX)
                fx?.PlayEffect(weightVal);
        }

    }

}