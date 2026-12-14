//  Distant Lands 2025
//  COZY: Stylized Weather 3
//  All code included in this file is protected under the Unity Asset Store Eula

using System.Collections.Generic;
using UnityEngine;



namespace DistantLands.Cozy.Data
{

    [System.Serializable]
    [CreateAssetMenu(menuName = "Distant Lands/Cozy/Perennial Profile", order = 361)]
    public class PerennialProfile : CozyProfile
    {
        public bool pauseTime;
        [Tooltip("Should this profile use a series of months for a more realistic year.")]
        public bool realisticYear;
        [Tooltip("Should this profile use a longer year every 4th year.")]
        public bool useLeapYear;

        [Tooltip("Should this system reset the time when it loads?")]
        public bool resetTimeOnStart = false;
        [Tooltip("设置起始时间。")]
        public MeridiemTime startTime = new MeridiemTime(9, 00);
        [Tooltip("设置时间流速。")]
        public float timeMovementSpeed = 1;
        [Tooltip("Change the rate at which time moves based on the current time.")]
        public bool modulateTimeSpeed = true;
        [Tooltip("设置时间速度倍率。")]
        public AnimationCurve timeSpeedMultiplier;
        [Tooltip("Will the day move to the next day at 12:00 midnight")]
        public bool progressDay = true;

        [System.Serializable]
        public class Month
        {

            public string name;
            public int days;

        }

        [MonthList]
        public Month[] standardYear = new Month[12] { new Month() { days = 31, name = "January"}, new Month() { days = 28, name = "Febraury" },
        new Month() { days = 31, name = "March"}, new Month() { days = 30, name = "April"}, new Month() { days = 31, name = "May"},
        new Month() { days = 30, name = "June"}, new Month() { days = 31, name = "July"}, new Month() { days = 31, name = "August"},
        new Month() { days = 30, name = "September"}, new Month() { days = 31, name = "October"}, new Month() { days = 30, name = "Novemeber"},
        new Month() { days = 31, name = "December"}};

        [MonthList]
        public Month[] leapYear = new Month[12] { new Month() { days = 31, name = "January"}, new Month() { days = 29, name = "Febraury" },
        new Month() { days = 31, name = "March"}, new Month() { days = 30, name = "April"}, new Month() { days = 31, name = "May"},
        new Month() { days = 30, name = "June"}, new Month() { days = 31, name = "July"}, new Month() { days = 31, name = "August"},
        new Month() { days = 30, name = "September"}, new Month() { days = 31, name = "October"}, new Month() { days = 30, name = "Novemeber"},
        new Month() { days = 31, name = "December"}};

        public enum DefaultYear { January, February, March, April, May, June, July, August, September, October, November, December }
        public enum TimeDivisors { Early, Mid, Late }

        public int daysPerYear = 48;

        public int GetRealisticDaysPerYear(int currentYear)
        {

            int i = 0;
            foreach (Month j in (useLeapYear && currentYear % 4 == 0) ? leapYear : standardYear) i += j.days;
            return i;


        }


    }

}