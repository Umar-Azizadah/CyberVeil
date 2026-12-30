using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CyberVeil.Colossus
{
    // Uses a pad for menu actions and gameplay intents for axes, movement and interactions.
    // Only instantiated inside an explicitly selected disposable slot.
    internal sealed partial class GuildProbe
    {
        internal static bool Driving { get; private set; }
        IEnumerator RunLoop(string route)
        {
            pad = InputSystem.AddDevice<Gamepad>();
            Driving = true;
            var initial = Read();
            Step("enter " + route);
            float next = Time.unscaledTime + .85f;
            bool held = false;
            string state = "", carry = "";
            float report = 0;
            bool captured = false;
            while (true)
            {
                yield return null;
                if (held) { Release(); held = false; continue; }
                if (Time.unscaledTime < next) continue;
                var hq = FindAnyObjectByType<HollowNave>();
                if (hq)
                {
                    if (hq.Loading || !hq.GetComponent<GuildTravel>()) continue;
                    if (state != hq.Panel)
                    {
                        state = hq.Panel;
                        Step("home " + state);
                        next = Time.unscaledTime + .65f;
                        continue;
                    }
                    Button(GamepadButton.South);
                    held = true;
                    next = Time.unscaledTime + .55f;
                    continue;
                }
                var fight = FindAnyObjectByType<Pilgrimage>();
                if (!fight || fight.Transferring || fight.GuildPage=="Title") continue;
                if (state != fight.GuildPage)
                {
                    state = fight.GuildPage;
                    Step(fight.FightState);
                    captured = false;
                    if (state=="Arrival" && fight.Depth==2)
                    {
                        if (carry!="") Check(fight.Carry==carry, "changed on continuation: " + fight.Carry);
                        Debug.Log("CV LOOP carry " + fight.Carry);
                        if (route=="Entry") break;
                    }
                    next = Time.unscaledTime + (state=="Arrival"?.1f:.7f);
                    continue;
                }
                if (state=="Run")
                {
                    if (Time.unscaledTime >= report)
                    {
                        Debug.Log("CV LOOP " + fight.FightState);
                        report = Time.unscaledTime + 5;
                    }
                    if (!captured && fight.RankNumber>0 && fight.Hits>0)
                    {
                        Capture("Fight" + fight.Depth);
                        captured = true;
                    }
                    continue;
                }
                var saved = Read();
                var input = GamepadButton.South;
                if (state=="Draft")
                {
                    Check(saved.run.pending && saved.run.phase==ExpeditionPhase.Reward,"draft was not saved");
                    if (!initial.inducted && initial.run==null && fight.Depth==1)
                        Check(fight.Hits>0,"draft before first exchange");
                    if (route=="Draft") break;
                    input = GamepadButton.North;
                }
                else if (state=="Evolve")
                {
                    Check(saved.run.evolving && saved.run.phase==ExpeditionPhase.Reward,"evolution was not saved");
                    if (route=="Evolve") break;
                }
                else if (state=="Decision")
                {
                    Check(saved.run.phase==ExpeditionPhase.Decision && saved.run.cargo==(fight.Depth==1?3:8) &&
                        saved.secured==initial.secured,"invalid decision");
                    Debug.Log("CV LOOP decision "+fight.Carry);
                    Capture("Decision"+fight.Depth);
                    if (fight.Depth==2)
                    {
                        Check((saved.learned&1)==1 && (saved.run.seals&1)==1,"Phantom missing");
                        break;
                    }
                    if (route=="Decision") break;
                    carry = fight.Carry;
                    input = GamepadButton.West;
                }
                else if (state=="Dead") throw new System.InvalidOperationException("fell during combat");
                Button(input);
                held = true;
                next = Time.unscaledTime + .45f;
            }
            yield return null;
            Driving = false;
            Debug.Log("CV LOOP PASS " + route);
        }
    }
}
