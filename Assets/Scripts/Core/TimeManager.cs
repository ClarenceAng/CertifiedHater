using System;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>
    /// In-game clock. Runs from the campaign's start hour to its end hour over realSecondsPerDay.
    /// Uses scaled delta time, so it stops automatically while the game is paused (timeScale = 0).
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance { get; private set; }

        float minutes;
        float startMinutes;
        float endMinutes;
        float minutesPerRealSecond;

        public bool Running { get; set; }
        public float CurrentMinutes => minutes;
        public float Normalized => Mathf.InverseLerp(startMinutes, endMinutes, minutes);
        public float RealSecondsRemaining => minutesPerRealSecond > 0f ? (endMinutes - minutes) / minutesPerRealSecond : 0f;
        public float Hour => minutes / 60f;

        public event Action OnDayEnded;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Init(CampaignConfig config)
        {
            startMinutes = config.startHour * 60f;
            endMinutes = config.endHour * 60f;
            minutes = startMinutes;
            minutesPerRealSecond = (endMinutes - startMinutes) / Mathf.Max(1f, config.realSecondsPerDay);
            Running = false;
        }

        void Update()
        {
            if (!Running) return;
            Tick(Time.deltaTime * minutesPerRealSecond);
        }

        /// <summary>Jump the clock forward (arguments cost time).</summary>
        public void AdvanceMinutes(float amount)
        {
            if (!Running || amount <= 0f) return;
            Tick(amount);
        }

        void Tick(float amount)
        {
            minutes += amount;
            if (minutes >= endMinutes)
            {
                minutes = endMinutes;
                Running = false;
                OnDayEnded?.Invoke();
            }
        }

        public string ClockString => FormatClock(minutes);

        public static string FormatClock(float totalMinutes)
        {
            int m = Mathf.FloorToInt(totalMinutes);
            int hour24 = (m / 60) % 24;
            int minute = m % 60;
            string suffix = hour24 < 12 ? "AM" : "PM";
            int hour12 = hour24 % 12;
            if (hour12 == 0) hour12 = 12;
            return $"{hour12:00}:{minute:00} {suffix}";
        }
    }
}
