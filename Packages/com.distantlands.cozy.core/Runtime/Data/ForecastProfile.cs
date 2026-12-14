//  Distant Lands 2025
//  COZY: Stylized Weather 3
//  All code included in this file is protected under the Unity Asset Store Eula

using System.Collections.Generic;
using UnityEngine;

namespace DistantLands.Cozy.Data
{

    [System.Serializable]
    [CreateAssetMenu(menuName = "Distant Lands/Cozy/Forecast Profile", order = 361)]
    public class ForecastProfile : CozyProfile
    {


        [Tooltip("只有此列表中的天气会参与自动预报。")]
        public List<WeatherProfile> profilesToForecast;

        [Tooltip("指定开始时使用的天气配置。")]
        public WeatherProfile initialProfile;
        [Tooltip("指定开始时使用的一组天气预报。")]
        public List<CozyEcosystem.WeatherPattern> initialForecast;

        public enum StartWeatherWith { [UnityEngine.InspectorName("随机（Random）")] Random, [UnityEngine.InspectorName("初始天气")] InitialProfile, [UnityEngine.InspectorName("初始预报")] InitialForecast }
        public StartWeatherWith startWeatherWith;

        [Tooltip("预先生成的天气预报数量。")]
        public int forecastLength;

    }

}

