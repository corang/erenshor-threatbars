using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace ThreatBars
{
    [BepInPlugin("com.corang.ThreatBars", "Threat Bars", "0.0.1")]
    public class Mod : BaseUnityPlugin
    {
        internal static ConfigEntry<float> WindowX;
        internal static ConfigEntry<float> WindowY;
        internal static ConfigEntry<float> WindowWidth;
        internal static ConfigEntry<float> WindowHeight;
        internal static ConfigEntry<bool> WindowLocked;

        public void Awake()
        {
            Logger.LogInfo("Threat Bars loaded!");

            WindowX = Config.Bind("Window", "X", 10f, "Threat window X position");
            WindowY = Config.Bind("Window", "Y", 50f, "Threat window Y position");
            WindowWidth = Config.Bind("Window", "Width", 300f, "Threat window width");
            WindowHeight = Config.Bind("Window", "Height", 60f, "Threat window height");
            WindowLocked = Config.Bind("Window", "Locked", false, "Lock the threat window in place");

            GameObject go = new GameObject("ThreatWindow");
            go.AddComponent<ThreatWindow>();
            DontDestroyOnLoad(go);
        }
    }
}
