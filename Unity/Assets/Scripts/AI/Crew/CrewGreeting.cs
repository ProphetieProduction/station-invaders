using System;
using System.Collections.Generic;
using UnityEngine;

namespace StationInvaders.Crew
{
    /// <summary>
    /// Twist "Ah, t'étais là ?" (Untitled Goose Game flavour).
    /// During the stealth beginning (board time before plan.stealthUntilSeconds) nobody greets the glue.
    /// After that, the first time the glue is in the open near a crew member, the planned first greeter
    /// (Idris if he notices it, otherwise the nearest member who does) greets it casually.
    /// Afterwards any crew member greets it casually again when it is in the open nearby.
    /// </summary>
    public class CrewGreeting
    {
        public enum Stage { DebutFurtif, AccueilPossible, GlueRemarquee, Accueillie }

        readonly GreetingPlan plan;
        readonly CrewMember[] crew;
        readonly GluePresence glue;
        readonly Dictionary<CrewMember, float> lastGreet = new Dictionary<CrewMember, float>();
        float noticeTimer;
        CrewMember candidate;

        public Stage CurrentStage { get; private set; } = Stage.DebutFurtif;
        public bool TwistDone => CurrentStage == Stage.Accueillie;
        public CrewMember FirstGreeter { get; private set; }
        public float FirstGreetingBoardTime { get; private set; } = -1f;
        public int GreetingCount { get; private set; }

        public event Action<CrewMember, float> Greeted;

        public CrewGreeting(GreetingPlan plan, CrewMember[] crew, GluePresence glue)
        {
            this.plan = plan ?? new GreetingPlan();
            this.crew = crew ?? new CrewMember[0];
            this.glue = glue;
        }

        public bool StealthBeginningOver(float boardTime) => boardTime >= plan.stealthUntilSeconds;

        bool Notices(CrewMember m)
        {
            if (m == null || glue == null || !glue.IsInTheOpen) return false;
            return Vector3.Distance(m.Position, glue.Position) <= plan.noticeRadius;
        }

        public void Tick(float boardTime, float dt)
        {
            if (!StealthBeginningOver(boardTime))
            {
                CurrentStage = Stage.DebutFurtif;
                noticeTimer = 0f;
                candidate = null;
                return;
            }

            if (!TwistDone)
            {
                if (CurrentStage == Stage.DebutFurtif) CurrentStage = Stage.AccueilPossible;
                candidate = ChooseFirstGreeter();
                if (candidate != null && candidate.CanGreet)
                {
                    CurrentStage = Stage.GlueRemarquee;
                    noticeTimer += dt;
                    if (noticeTimer >= plan.noticeSeconds)
                    {
                        candidate.StartGreeting(glue.transform, plan.greetingSeconds);
                        FirstGreeter = candidate;
                        FirstGreetingBoardTime = boardTime;
                        GreetingCount++;
                        lastGreet[candidate] = boardTime;
                        CurrentStage = Stage.Accueillie;
                        Greeted?.Invoke(candidate, boardTime);
                    }
                }
                else
                {
                    noticeTimer = 0f;
                    if (candidate == null) CurrentStage = Stage.AccueilPossible;
                }
                return;
            }

            // After the twist: casual greetings whenever the glue is in the open near someone.
            foreach (var m in crew)
            {
                if (m == null || !m.CanGreet || m.IsMoving || !Notices(m)) continue;
                if (lastGreet.TryGetValue(m, out float last) && boardTime - last < plan.repeatCooldownSeconds) continue;
                m.StartGreeting(glue.transform, plan.greetingSeconds);
                lastGreet[m] = boardTime;
                GreetingCount++;
                Greeted?.Invoke(m, boardTime);
            }
        }

        CrewMember ChooseFirstGreeter()
        {
            CrewMember planned = null, nearest = null;
            float best = float.PositiveInfinity;
            foreach (var m in crew)
            {
                if (!Notices(m)) continue;
                if (m.memberId == plan.firstGreeter) planned = m;
                float d = Vector3.Distance(m.Position, glue.Position);
                if (d < best) { best = d; nearest = m; }
            }
            return planned != null ? planned : nearest;
        }
    }
}
