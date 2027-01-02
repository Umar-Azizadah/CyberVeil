using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace CyberVeil.Colossus
{
    public sealed partial class Pilgrimage
    {
        bool GuildDriving => GuildRun && GuildProbe.Driving;
        internal string FightState => $"{page} depth={run.depth} zone={GuildZone} hunt={EliteHunt} {pos} hp={hp:F1} wave={response}/{volley} alive={survivors} hits={hitCount} kills={run.hiveKills}";
        internal string Carry => $"{run.id} hp={hp:R} veil={gauge:R} growth={run.growth} xp={run.experience} relics={run.relics} awake={run.awakened} corruption={run.corruption} cargo={run.cargo} timers={Max(0,blinkCD):R},{Max(0,phantomCD):R},{Max(0,gravityCD):R},{Max(0,surge):R}";
        internal int Depth => run.depth;
        internal bool Confirming => confirmAbandon;
        internal bool EndingReady => page==Page.End && elapsed>1.45f;
        internal int Hits => hitCount;
        internal void PrimeStress()
        {
            // Only the disposable stress profile starts a draft at the third circuit.
            if(!GuildDriving || !ExpeditionStore.GuildTesting || page!=Page.Draft || run.drafts!=0)return;
            run.corruption=3;
            profile.learned=3;
        }
        internal bool ImpactVisible => impactArc!=zero && impulseAge<impulseLength;
        internal float ShakeScale => impactScale;
        internal bool Dense => InWave && fighting>2.1f && survivors>=2;
        internal bool AtShrine => GuildLesson && !found[WingZone-1];
        internal int RankNumber => InWave ? volley : 0;

        // Drive the same PlayerStep and Explore paths as player input. Derive the
        // next goal from live objective state so a resumed slot needs no waypoint.
        internal string CampaignMoment {
            get {
                if(CampaignHeart) return finished?"Altar":arrival>0?"Arrival":ward?"Ward":
                    guardianOwner==boss?"Recall":awakeBoss?(boss.angry?"Pulse":"Vesper"):"Gate";
                if(CampaignSpine)return waveLive?"Front":revealed?"Skyline":"Approach";
                return GuildLesson&&!found[WingZone+1]?"Detour":"";
            }
        }
        internal bool FrontierValid => !CampaignHeart || SpineCleared && !InWave && boss.life==1720 &&
            !foes.Exists(e=>e!=boss && e.room!=5 && e.hp>0) && (!awakeBoss || pos.z>=91);
        internal bool CorrectRecall => guardianOwner==boss && run.corruption==4 &&
            run.lastWing==3-profile.campaign.wing && glassAttack==(run.lastWing==1);

        Intent GuildPilot(float dt)
        {
            if (!GuildDriving || !GuildRun || page != Page.Run || run.phase == ExpeditionPhase.Decision)
                return default;

            if(kitDriving)return kitInput;
            if(GuildProbe.Idle || arrival>0) return default;
            if(GuildProbe.FallAt==run.depth && !GuildLesson){
                var victimGoal=GuildZone switch {0=>At(0,-8),3=>At(0,41),4=>At(0,76),5=>At(0,107),_=>At(checkpoint.x,9)};
                return new Intent { walk=(victimGoal-pos).normalized, run=true };
            }
            bool nave = GuildZone == 0;
            var cmd = new Intent { run = true };
            Vector3 goal = nave ? At(0, 0) : At(checkpoint.x,11);
            var foe = InWave ? NearestDefender() : Closest(awakeBoss?32:CampaignSpine?23:CampaignCrossing?20:10.5f);
            if(CampaignHeart && ward && pulse>0 && pulse<.12f && !mercyReady && blinkCD<=0)
                return new Intent { dodge=true, walk=right };
            if (blinkCD <= 0 && (InDanger(.03f)||PilotSpineDodge()||PilotGuardianDodge()))
            {
                // Blink through the attacker so the next swing can riposte.
                return new Intent { dodge = true, walk = foe == null ? forward : (foe.p - pos).normalized };
            }

            if (foe != null)
            {
                goal = foe.p;
                float distance = Distance(pos, goal);
                cmd.power = gauge >= 100;
                cmd.light = distance < 3.65f;
                if ((InWave || GuildZone>=3) && distance < 6)
                {
                    cmd.gravity = CampaignRun ? run.supportCharge>=100 : Learned(1) && gravityCD <= 0;
                    cmd.phantom = CampaignRun ? !CampaignHeart&&SignatureCharges>0&&!AnchorReady : Learned(0) && !cmd.gravity && phantomCD <= 0;
                }
                if (counterTime <= 0 && swing < 0 && distance < 4.5f &&
                    (foe.kind == Bearer || IsGuardian(foe)) && charge < .79f)
                {
                    cmd.light = false;
                    cmd.heavy = true;
                }
            }
            else if (InWave) return default; // Waiting for the next rank to emerge.
            else if(CampaignHeart){
                goal=At(0,120);
                cmd.use=finished;
            }
            else if(CampaignSpine)goal=At(0,80);
            else if(CampaignCrossing){
                if(!WaveWon(3)||BonusFight)return default;
                if(GuildProbe.Treatment!=0 && run.garden==0){
                    goal=pos.z>33.1f?At(0,32):At(-15,32);
                    cmd.use=true;
                }else goal=pos.x< -1?At(0,32):At(0,49.6f);
            }
            else if (nave && (Initiation || GuildProbe.Detours) && !found[4] && pos.z < -21)
            {
                goal = city.shrines[4].position;
                cmd.use = true;
            }
            else if (!nave && (GuildLesson || WaveWon(GuildZone) && RoomCleared(GuildZone)))
            {
                int index = WingZone-1;
                if(GuildProbe.Detours && !found[index+2] && GuildLesson){
                    goal=city.shrines[index+2].position;
                    cmd.use=true;
                }else if(GuildProbe.Detours && CampaignRun && GuildLesson && run.routeChoice==0){
                    goal=WingDial;
                    cmd.use=true;
                }else if(Abs(pos.x)>40 && GuildLesson){
                    goal=At(checkpoint.x,12);
                }else if (!found[index])
                {
                    goal = city.shrines[index].position;
                    cmd.use = true;
                }
                else if (city.Closed(index))
                {
                    // Approach from inside the court. The seal itself is beyond the arena bounds.
                    goal = At(checkpoint.x,24);
                    if (Distance(pos, Cathedral.Seals[index]) < 5.5f)
                    {
                        if(CampaignRun){cmd.use=true;return cmd;}
                        cmd.phantom = index==0 && phantomCD<=0;
                        cmd.gravity = index==1 && gravityCD<=0;
                    }
                }
                else return default;
            }
            else if (nave && WaveWon(0)) return default;

            goal.y = 0;
            var delta = goal - pos;
            if (delta.magnitude > (foe == null ? .58f : 2.35f)) cmd.walk = delta.normalized;
            if (locked == null && delta.sqrMagnitude > .2f)
                yaw = LerpAngle(yaw, Atan2(delta.x, delta.z) * Rad2Deg, dt * 9);
            return cmd;
        }
    }
}
