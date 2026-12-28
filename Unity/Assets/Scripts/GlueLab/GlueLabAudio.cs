using UnityEngine;

namespace StationInvaders.Lab
{
    public class GlueLabAudio : MonoBehaviour
    {
        public AudioClip ambience, crawl, grip, stretch, release, flatten, rise, swallow, chirp;
        AudioSource feet, air, voice;
        readonly AudioSource[] effects = new AudioSource[6];
        int next;
        float coldTime, reply;
        bool wasFlat, loaded, chilled;
        public bool Cold => chilled;

        AudioSource Source(AudioClip loop = null, float volume = 0)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            if (loop)
            {
                source.clip = loop;
                source.loop = true;
                source.volume = volume;
                source.Play();
            }
            return source;
        }

        void Awake()
        {
            air = Source(ambience,.18f);
            feet = Source(crawl);
            voice = Source();
            for (int i=0;i<effects.Length;i++) effects[i] = Source();
        }

        public void Play(AudioClip clip, float gain, float pitch = 1)
        {
            var source = effects[next++ % effects.Length];
            source.pitch = pitch*Random.Range(.94f,1.06f);
            source.volume = gain;
            source.clip = clip;
            source.Play();
        }

        public void Tick(float motion, float draw, bool flat, bool cold, float dt)
        {
            feet.volume = Mathf.MoveTowards(feet.volume,motion*.34f,dt*2);
            feet.pitch = .88f+.33f*motion;
            air.volume = Mathf.MoveTowards(air.volume,flat ? .09f : .18f,dt*.35f);
            if (flat != wasFlat) Play(flat ? flatten : rise,.25f,1.18f);
            wasFlat = flat;
            if (draw > .44f && !loaded)
            {
                Play(stretch,.22f,.93f);
                loaded = true;
            }
            if (draw < .1f) loaded = false;
            if (!cold)
            {
                coldTime = 0;
                chilled = false;
                return;
            }
            coldTime += dt;
            if (coldTime > .23f && (!chilled || Time.time > reply))
            {
                voice.pitch = Random.Range(.76f,.93f);
                voice.PlayOneShot(chirp,.54f);
                reply = Time.time + Random.Range(7f,11f);
                chilled = true;
            }
        }
    }
}
