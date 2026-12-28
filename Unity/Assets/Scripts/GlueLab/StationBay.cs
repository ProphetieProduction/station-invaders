using UnityEngine;

namespace StationInvaders.Lab
{
    // Authored in metres. The lab instantiates this module at its simulation scale.
    public class StationBay : MonoBehaviour
    {
        public BoxCollider shutter, isolation, drawer;
        public Transform[] crew, cleaners, samples;
        public Transform coffee, belt, recycle, reader, mimic, tool, gas, signal;
        public Transform[] ports;
        public AudioClip[] voices;
        public Transform pip, canopy;
        public AudioClip[] moments;
        public Crew.CrewSchedule schedule;
        public Material dayStrip;
        public TextAsset[] flights;
        public Texture2D[] suitMaps;
        public Transform[] indicators;
        public Transform lift, hatch, lure;
        public Transform launch, gateStart, coolingVent;
        public Material sky;
        public const float Width = 14, Length = 24, Height = 12;
        public const float Gap = .028f;
    }
}
