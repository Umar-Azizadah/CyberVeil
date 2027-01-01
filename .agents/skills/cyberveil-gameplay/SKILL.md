---
name: cyberveil-gameplay
description: Implement CyberVeil combat, encounters, campaign economy and persistence. For regressions start with cyberveil-diagnostics.
---

# Trace one player action

Search Assets/Scripts/Colossus for the affected member with rg. Follow partial classes from the actual scene caller before touching similarly named legacy systems.

- Trace Input System sampling through Pilgrimage.Combat, damage and Pilgrimage.Impact. Check buffering, dodge interrupts, one hit per intended target and synchronization of axe contact, sound and feedback at different frame rates.
- Follow Pilgrimage.Encounter and Pilgrimage.Waves into Pilgrimage.Decision. Test the last distant survivor and exactly one boundary becoming available.
- Follow HollowNave through GuildTravel and the relevant CampaignShop, CampaignLedger, GuildLedger or ExpeditionStore member. Identify the owner and durable write for each changed value.

For persistence, specify expected deltas on continue, extraction, death and reload. Exercise zero funds and duplicate settlement. Extend the nearest *Tests.cs and trace its invocation. Several are custom self-tests. Confirm execution through a probe or add the missing call in the appropriate test path. Check compilation and select the affected cyberveil-playtest cases.
