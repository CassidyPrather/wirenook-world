using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using VRC.Dynamics;
using VRC.SDK3.ClientSim;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDKBase;
using VRC.Udon;
using Wirenook.SkillChecks;
using Wirenook.World.Core;
using Wirenook.World.Editor;

namespace Wirenook.World.UnityTests
{
    /// <summary>
    /// The generated world, played in ClientSim. scripts/test-playmode.sh runs these headless.
    ///
    /// These are edit-mode tests that enter play mode themselves, with the world scene open, so
    /// ClientSim starts the way it does when a person presses Play: before the scene loads, holding
    /// Udon back until the local player exists. Entering play mode reloads the domain, and the test
    /// carries on after it with every local variable reset; anything needed afterwards is looked up
    /// afterwards.
    ///
    /// That includes the object the compiler makes to hold what a lambda captures, so a test that
    /// used lambdas after entering play mode would find it null. Hence the shape of every test
    /// here: enter play mode, then hand over to a second method, which is only created afterwards.
    ///
    /// In an edit-mode test `yield return null` waits for the editor's next tick, not the game's
    /// next frame: about a hundred pass per frame. Wait on a condition with <see cref="Until"/>,
    /// never on a number of yields.
    ///
    /// What touches the checks here are the world's own contact senders: the tools from the rack,
    /// moved by the test, and loose senders the test makes. ClientSim's player has no avatar
    /// contacts, so nothing here shows an avatar's hand doing the same; the checks cannot tell.
    ///
    /// ClientSim reads its settings from EditorPrefs, which are per machine, not per project. The
    /// tests do not change them; they stop with a message if ClientSim is switched off.
    /// </summary>
    public class WorldPlayTests
    {
        private const float ReadyTimeout = 30f;

        /// <summary>Called in the test itself, as the last thing before entering play mode.</summary>
        private static void OpenWorld()
        {
            Assert.IsTrue(ClientSimSettings.Instance.enableClientSim,
                "ClientSim is disabled on this machine (VRChat SDK > ClientSim Settings); these tests need it.");
            Assert.IsTrue(ClientSimSettings.Instance.spawnPlayer,
                "ClientSim is set not to spawn a player on this machine; these tests need one.");
            EditorSceneManager.OpenScene(WorldBuild.ScenePath, OpenSceneMode.Single);
        }

        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            if (EditorApplication.isPlaying) yield return new ExitPlayMode();
        }

        // ---- arriving ----

        [UnityTest]
        public IEnumerator TheLocalPlayerSpawnsOnTheIndex()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheLocalPlayerSpawnsOnTheIndexPlayed();
        }

        private static IEnumerator TheLocalPlayerSpawnsOnTheIndexPlayed()
        {
            VRCPlayerApi player = Networking.LocalPlayer;
            Assert.IsTrue(player.isLocal);
            Assert.IsTrue(player.isMaster, "alone in the instance, the local player is its master");

            Vector3 spawn = GameObject.Find("World/Index/Spawn").transform.position;
            Vector3 position = player.GetPosition();
            Assert.Less(Vector2.Distance(new Vector2(position.x, position.z), new Vector2(spawn.x, spawn.z)), 2f,
                $"player at {position}, spawn at {spawn}");
            Assert.IsFalse(Shown("World/Review"), "the review cameras are editor-only and ClientSim removes them");
            yield break;
        }

        // ---- light volumes ----

        [UnityTest]
        public IEnumerator TheLightVolumesAreSwitchedOnAsTheWorldStarts()
        {
            OpenWorld();
            // Shader globals outlive play mode, and the editor may have set these while the scene
            // was open. Only what the manager's Udon program does once the world starts should count.
            Shader.SetGlobalFloat("_UdonLightVolumeCount", 0f);
            Shader.SetGlobalFloat("_UdonLightVolumeEnabled", 0f);
            Shader.SetGlobalFloat("_UdonPointLightVolumeCount", 0f);
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheLightVolumesAreSwitchedOnAsTheWorldStartsPlayed();
        }

        private static IEnumerator TheLightVolumesAreSwitchedOnAsTheWorldStartsPlayed()
        {
            yield return Until(() => Shader.GetGlobalFloat("_UdonLightVolumeCount") >= 2f, 5f);
            Assert.AreEqual(2f, Shader.GetGlobalFloat("_UdonLightVolumeCount"), "the volume room's and the darkroom's");
            Assert.AreEqual(1f, Shader.GetGlobalFloat("_UdonLightVolumeEnabled"), "shaders are told light volumes are on");
            Assert.IsNotNull(Shader.GetGlobalTexture("_UdonLightVolume"), "the baked atlas is handed to shaders");
            yield return Until(() => Shader.GetGlobalFloat("_UdonPointLightVolumeCount") == 1f, 3f);
            Assert.AreEqual(1f, Shader.GetGlobalFloat("_UdonPointLightVolumeCount"), "the campfire's light, and no other room's");

            Transform games = GameObject.Find("World/Games").transform;
            Networking.LocalPlayer.TeleportTo(games.position + Vector3.up * 0.1f, Quaternion.identity);
            yield return Until(() => Shader.GetGlobalFloat("_UdonPointLightVolumeCount") == 3f, 3f);
            Assert.AreEqual(3f, Shader.GetGlobalFloat("_UdonPointLightVolumeCount"), "the games' three, and not the campfire's");
        }

        // ---- a check, and what is sent about it ----

        // ---- the dungeon ----

        [UnityTest]
        public IEnumerator WhoeverArrivesCanJump()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return WhoeverArrivesCanJumpPlayed();
        }

        private static IEnumerator WhoeverArrivesCanJumpPlayed()
        {
            // VRChat gives a player no jump at all until a world does; this one does as they join.
            yield return Until(() => Networking.LocalPlayer.GetJumpImpulse() > 0f, 3f);
            Assert.AreEqual(3f, Networking.LocalPlayer.GetJumpImpulse(), 0.001f, "the jump VRChat's own example world gives");
            Assert.AreEqual(2f, Networking.LocalPlayer.GetWalkSpeed(), 0.001f, "walking at VRChat's usual speed");
            Assert.AreEqual(4f, Networking.LocalPlayer.GetRunSpeed(), 0.001f, "running at VRChat's usual speed");
            Assert.AreEqual(2f, Networking.LocalPlayer.GetStrafeSpeed(), 0.001f, "strafing at VRChat's usual speed");
        }

        [UnityTest]
        public IEnumerator ALogByTheFireIsASeat()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return ALogByTheFireIsASeatPlayed();
        }

        private static IEnumerator ALogByTheFireIsASeatPlayed()
        {
            GameObject seat = GameObject.Find("World/Index/Camp/Log 0/Seat 0");
            Assert.IsNotNull(seat, "no seat on the first log");
            var station = seat.GetComponent<VRC.SDK3.Components.VRCStation>();
            Assert.IsNotNull(station, "a seat is a station");
            Vector3 before = Networking.LocalPlayer.GetPosition();
            Assert.Greater(Vector3.Distance(before, seat.transform.position), 5f, "the player starts by the switch for night, not by the fire");

            Press("World/Index/Camp/Log 0/Seat 0");
            yield return Until(() => Vector3.Distance(Networking.LocalPlayer.GetPosition(), seat.transform.position) < 1f, 3f);
            Assert.Less(Vector3.Distance(Networking.LocalPlayer.GetPosition(), seat.transform.position), 1f, "using it puts the player on the log");

            var heat = GameObject.Find("World/Index/Camp/Heat").GetComponent<VRCContactSender>();
            CollectionAssert.Contains(heat.collisionTags, SkillTags.Fire, "and the fire is fire to anything that asks");

            // Stand up before play mode ends: ClientSim throws if it has to clear a station that is in use.
            station.ExitStation(Networking.LocalPlayer);
            yield return Seconds(0.3f);
        }

        [UnityTest]
        public IEnumerator AMirrorIsOnlyOnForWhoeverSwitchedIt()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return AMirrorIsOnlyOnForWhoeverSwitchedItPlayed();
        }

        private static IEnumerator AMirrorIsOnlyOnForWhoeverSwitchedItPlayed()
        {
            foreach (string mirror in new[] { "World/Avatars/Mirror Stand/", "World/Tests/Rooms/Light Rooms/Mirror Hall/" })
            {
                Assert.IsFalse(Shown(mirror + "Mirror"), "a mirror starts off: it draws the world twice");
                Press(mirror + "Mirror Switch");
                yield return Until(() => Shown(mirror + "Mirror"), 1f);
                Assert.IsTrue(Shown(mirror + "Mirror"), "its switch turns it on");

                // It is seen from its -Z side, so that side has to be the one people stand on.
                Transform glass = GameObject.Find(mirror + "Mirror").transform;
                Vector3 stood = mirror.StartsWith("World/Avatars", StringComparison.Ordinal)
                    ? GameObject.Find("World/Avatars").transform.position
                    : glass.parent.position;
                Assert.Less(Vector3.Dot(glass.forward, stood - glass.position), 0f, "the mirror faces where people stand");
                Press(mirror + "Mirror Switch");
                yield return Until(() => !Shown(mirror + "Mirror"), 1f);
                Assert.IsFalse(Shown(mirror + "Mirror"), "and off again");
            }

            // Beside the hall's mirror: post-processing off for whoever presses it, and on again.
            const string hall = "World/Tests/Rooms/Light Rooms/Mirror Hall/";
            Assert.IsTrue(Shown("World/Post Processing"), "post-processing starts on");
            Press(hall + "Post Switch");
            yield return Until(() => !Shown("World/Post Processing"), 1f);
            Assert.IsFalse(Shown("World/Post Processing"), "its switch turns post-processing off");
            Press(hall + "Post Switch");
            yield return Until(() => Shown("World/Post Processing"), 1f);
            Assert.IsTrue(Shown("World/Post Processing"), "and on again");

            // In Lazuli's own place, the button: one blood type shown, whichever is drawn.
            const string sheet = "World/Lazuli/Lectern/Sheet/";
            string[] types = { "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-" };
            Assert.AreEqual(0, types.Count(type => Shown(sheet + "Result " + type)), "no blood type is shown before the button is pressed");
            for (int press = 0; press < 3; press++)
            {
                Press(sheet + "Button");
                yield return Until(() => types.Count(type => Shown(sheet + "Result " + type)) == 1, 1f);
                Assert.AreEqual(1, types.Count(type => Shown(sheet + "Result " + type)), "each press shows exactly one blood type");
            }
        }

        [UnityTest]
        public IEnumerator TheWorldIsNotSilent()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheWorldIsNotSilentPlayed();
        }

        private static IEnumerator TheWorldIsNotSilentPlayed()
        {
            yield return Seconds(0.5f);
            // The wind and the campfire: each a loop that is playing, with
            // VRChat's own settings beside it and no gain added.
            string[] fires = { "World/Wind", "World/Index/Camp/Crackle" };
            foreach (string path in fires)
            {
                GameObject found = GameObject.Find(path);
                Assert.IsNotNull(found, "no sound at " + path);
                var source = found.GetComponent<AudioSource>();
                Assert.IsNotNull(source.clip, path + " has nothing to play");
                Assert.IsTrue(source.loop && source.isPlaying, path + " is a loop that plays from the start");
                Assert.LessOrEqual(source.volume, 0.6f, path + " is quiet enough to talk over");
                var spatial = found.GetComponent<VRC.SDK3.Components.VRCSpatialAudioSource>();
                Assert.IsNotNull(spatial, path + " would be given ten decibels and forty metres by VRChat");
                Assert.AreEqual(0f, spatial.Gain, 0.001f);
                Assert.AreEqual(source.maxDistance, spatial.Far, 0.001f);
                // The wind comes from nowhere; a fire comes from the fire.
                Assert.AreEqual(path != "World/Wind", spatial.EnableSpatialization, path + " is placed, or not, as it should be");
            }
        }

        // ---- the rest of the world ----

        [UnityTest]
        public IEnumerator WhatIsHitFallsOverAndGetsUp()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return WhatIsHitFallsOverAndGetsUpPlayed();
        }

        private static IEnumerator WhatIsHitFallsOverAndGetsUpPlayed()
        {
            UdonBehaviour dummy = Check("World/Tests/Rooms/Contact Lab/Range/Dummy/Body/Feeler");
            GameObject shot = Loose(Centre(dummy), SkillTags.Projectile, SkillTags.Damage, SkillTags.DamageSharp);
            yield return Until(() => State(dummy) == SkillClock.Complete, 2f);
            Assert.AreEqual(SkillClock.Complete, State(dummy), "a projectile knocks it over at once");
            UnityEngine.Object.Destroy(shot);

            yield return Until(() => State(dummy) != SkillClock.Complete, 4f);
            Assert.AreEqual(SkillClock.Idle, State(dummy), "two seconds later it stands up by itself");
        }

        [UnityTest]
        public IEnumerator TheBoardLightsALampForEachTagThatTouches()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheBoardLightsALampForEachTagThatTouchesPlayed();
        }

        private static IEnumerator TheBoardLightsALampForEachTagThatTouchesPlayed()
        {
            yield return LightTorch(Torch);
            Transform plate = GameObject.Find("World/Tests/Rooms/Contact Lab/Board/Plate").transform;
            Assert.IsFalse(Shown("World/Tests/Rooms/Contact Lab/Board/Lamp Fire"), "nothing touching, nothing lit");

            Touch(Torch, plate.position, Flame);
            yield return Until(() => Shown("World/Tests/Rooms/Contact Lab/Board/Lamp Fire"), 2f);
            Assert.IsTrue(Shown("World/Tests/Rooms/Contact Lab/Board/Lamp Fire"));
            Assert.IsTrue(Shown("World/Tests/Rooms/Contact Lab/Board/Lamp Hot"));
            Assert.IsFalse(Shown("World/Tests/Rooms/Contact Lab/Board/Lamp Cold"));

            Rest(Torch);
            yield return Until(() => !Shown("World/Tests/Rooms/Contact Lab/Board/Lamp Fire"), 2f);
            Assert.IsFalse(Shown("World/Tests/Rooms/Contact Lab/Board/Lamp Fire"), "taken away, the lamp goes out");
        }

        [UnityTest]
        public IEnumerator TheCampfireEmitsWhileItBurnsAndNotWhenItIsOut()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheCampfireEmitsWhileItBurnsAndNotWhenItIsOutPlayed();
        }

        private static IEnumerator TheCampfireEmitsWhileItBurnsAndNotWhenItIsOutPlayed()
        {
            yield return LightTorch(Torch);
            UdonBehaviour fire = Check("World/Tests/Rooms/Contact Lab/Emitters/Campfire/Hearth");
            yield return Seconds(0.5f);
            Assert.AreEqual(SkillClock.Complete, State(fire), "the campfire starts lit");
            Assert.IsTrue(Shown("World/Tests/Rooms/Contact Lab/Emitters/Campfire/Emitter"), "and emits");

            GameObject ice = Loose(Centre(fire), SkillTags.Cold, SkillTags.Freezer);
            yield return Until(() => State(fire) == SkillClock.Idle, 6f);
            Assert.AreEqual(SkillClock.Idle, State(fire), "ice puts it out");
            Assert.IsFalse(Shown("World/Tests/Rooms/Contact Lab/Emitters/Campfire/Emitter"), "and an unlit fire emits nothing");

            UnityEngine.Object.Destroy(ice);
            Touch(Torch, fire, Flame);
            yield return Until(() => State(fire) == SkillClock.Complete, 5f);
            Rest(Torch);
            yield return Seconds(1f);
            Assert.AreEqual(SkillClock.Complete, State(fire), "relit, it keeps itself going");
        }

        [UnityTest]
        public IEnumerator ShapesAreTakenInOrderAndThenTheGateOpens()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return ShapesAreTakenInOrderAndThenTheGateOpensPlayed();
        }

        private static IEnumerator ShapesAreTakenInOrderAndThenTheGateOpensPlayed()
        {
            const string course = "World/Tests/Rooms/Contact Lab/Shape Course/";
            UdonBehaviour pyramid = Check(course + "Pyramid/Check");
            UdonBehaviour cube = Check(course + "Cube/Check");
            UdonBehaviour ball = Check(course + "Ball/Check");
            Assert.IsTrue(Shown(course + "Pyramid/Turn/Shape"), "the first shape is on show");
            Assert.IsFalse(Shown(course + "Cube/Turn/Shape"), "the others are not");
            Assert.IsTrue(Shown(course + "Gate/Bars"));

            // A hand where the ball will be: out of turn, it takes nothing.
            GameObject early = Loose(Centre(ball), SkillTags.Hand);
            yield return Until(() => Contacts(ball) == 1, 2f);
            yield return Seconds(0.4f);
            Assert.AreNotEqual(SkillClock.Complete, State(ball), "only the next shape counts");
            UnityEngine.Object.Destroy(early);
            yield return Until(() => Contacts(ball) == 0, 3f);

            UdonBehaviour[] order = { pyramid, cube, ball };
            string[] names = { "Pyramid", "Cube", "Ball" };
            for (int i = 0; i < order.Length; i++)
            {
                UdonBehaviour shape = order[i];
                string name = names[i];
                yield return Until(() => Shown(course + name + "/Turn/Shape"), 2f);
                Assert.IsTrue(Shown(course + name + "/Turn/Shape"), name + " is now the one on show");
                GameObject touch = Loose(Centre(shape), i == 1 ? SkillTags.Foot : SkillTags.Hand);
                yield return Until(() => State(shape) == SkillClock.Complete, 2f);
                Assert.AreEqual(SkillClock.Complete, State(shape), name + " is taken by a touch");
                UnityEngine.Object.Destroy(touch);
                yield return Until(() => !Shown(course + name + "/Turn/Shape"), 2f);
                Assert.IsFalse(Shown(course + name + "/Turn/Shape"), "and goes");
            }

            yield return Until(() => !Shown(course + "Gate/Bars"), 2f);
            Assert.IsFalse(Shown(course + "Gate/Bars"), "the ball taken, the gate is open");

            Press(course + "Start Over");
            yield return Until(() => Shown(course + "Gate/Bars") && Shown(course + "Pyramid/Turn/Shape"), 2f);
            Assert.IsTrue(Shown(course + "Gate/Bars") && Shown(course + "Pyramid/Turn/Shape"), "starting over puts the first shape and the gate back");
        }

        [UnityTest]
        public IEnumerator TheKioskLimitsWhatIsCarried()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheKioskLimitsWhatIsCarriedPlayed();
        }

        private static IEnumerator TheKioskLimitsWhatIsCarriedPlayed()
        {
            yield return Seconds(0.5f);

            const string kiosk = "World/Tests/Rooms/Contact Lab/Kiosk/";
            Func<string, bool> lit = tag => Shown(kiosk + "Lamp " + tag);

            Press(kiosk + "Button Fire");
            yield return Until(() => lit("Fire"), 2f);
            Assert.IsTrue(lit("Fire"), "one element");

            Press(kiosk + "Button Cold");
            yield return Until(() => lit("Cold"), 2f);
            Assert.IsTrue(lit("Cold"));
            Assert.IsFalse(lit("Fire"), "a second element takes the first one's place: one from that group");

            Press(kiosk + "Button Technician");
            yield return Until(() => lit("Technician"), 2f);
            Assert.IsTrue(lit("Technician") && lit("Cold"), "one trade beside the element: two in all");

            // The sender that follows the player now carries exactly those two tags.
            VRCContactSender[] badges = UnityEngine.Object.FindObjectsByType<VRCContactSender>(FindObjectsSortMode.None)
                .Where(sender => sender.name.StartsWith("Badge", StringComparison.Ordinal) && sender.enabled).ToArray();
            Assert.AreEqual(1, badges.Length, "one badge is live: the local player's");
            CollectionAssert.AreEquivalent(new[] { SkillTags.Cold, SkillTags.Technician }, badges[0].collisionTags);
            Assert.Less(Vector3.Distance(badges[0].transform.position, Networking.LocalPlayer.GetPosition()), 2.5f, "and it is where the player is");

            Press(kiosk + "Button none");
            yield return Until(() => !lit("Cold") && !lit("Technician"), 2f);
            Assert.IsFalse(lit("Cold") || lit("Technician"), "put down");
        }

        // ---- the tools and where they live ----

        private const string Torch = "World/Index/Camp/Torch", Flame = "Flame/Heat";

        /// <summary>Holds a torch's wick in the campfire until it burns: the torches start unlit.</summary>
        private static IEnumerator LightTorch(string torch)
        {
            UdonBehaviour wick = Check(torch + "/Wick");
            Touch(torch, GameObject.Find("World/Index/Camp/Heat").transform.position, "Wick");
            yield return Until(() => State(wick) == SkillClock.Complete, 4f);
            Assert.AreEqual(SkillClock.Complete, State(wick), "the campfire lights " + torch);
            yield return Until(() => Shown(torch + "/" + Flame), 1f);
        }

        [UnityTest]
        public IEnumerator LeavingTheLabPutsTheBadgeDown()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return LeavingTheLabPutsTheBadgeDownPlayed();
        }

        private static IEnumerator LeavingTheLabPutsTheBadgeDownPlayed()
        {
            const string kiosk = "World/Tests/Rooms/Contact Lab/Kiosk/";
            // Into the lab, a step in front of the kiosk, wherever the lab now is.
            Transform stand = GameObject.Find("World/Tests/Rooms/Contact Lab/Kiosk").transform;
            Networking.LocalPlayer.TeleportTo(stand.position - stand.forward * 1.2f + Vector3.up * 0.1f, Quaternion.identity);
            yield return Seconds(0.5f);
            Press(kiosk + "Button Fire");
            yield return Until(() => Shown(kiosk + "Lamp Fire"), 2f);
            Assert.IsTrue(Shown(kiosk + "Lamp Fire"), "carrying fire from the kiosk");

            Networking.LocalPlayer.TeleportTo(new Vector3(0f, 0.1f, -8.5f), Quaternion.identity);
            yield return Until(() => !Shown(kiosk + "Lamp Fire"), 3f);
            Assert.IsFalse(Shown(kiosk + "Lamp Fire"), "out of the lab, it is put down");
        }

        [UnityTest]
        public IEnumerator AToolLeftLyingGoesHome()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return AToolLeftLyingGoesHomePlayed();
        }

        private static IEnumerator AToolLeftLyingGoesHomePlayed()
        {
            GameObject torch = GameObject.Find(Torch);
            Vector3 home = torch.transform.position;
            UdonBehaviour tether = torch.GetComponents<UdonBehaviour>().First(udon => udon.TryGetProgramVariable("wait", out object _));
            // Two minutes is a long test: the same rule at one second.
            tether.SetProgramVariable("wait", 1f);
            torch.transform.position = home + new Vector3(0f, 0f, -6f);
            yield return Until(() => Vector3.Distance(torch.transform.position, home) < 0.1f, 5f);
            Assert.Less(Vector3.Distance(torch.transform.position, home), 0.1f, "left lying away from the camp, it goes back");
        }

        // ---- gates, ways, panels and mains ----

        /// <summary>The UdonBehaviour on that object that has a variable of that name.</summary>
        private static UdonBehaviour Udon(string path, string variable)
        {
            GameObject found = GameObject.Find(path);
            Assert.IsNotNull(found, "no object at " + path);
            UdonBehaviour udon = found.GetComponents<UdonBehaviour>().FirstOrDefault(each => each.TryGetProgramVariable(variable, out object _));
            Assert.IsNotNull(udon, $"nothing on {path} has a {variable}");
            return udon;
        }

        private static T Value<T>(UdonBehaviour udon, string variable)
        {
            return (T)udon.GetProgramVariable(variable);
        }

        /// <summary>The number of the gate at that path, as the map counts them.</summary>
        private static int GateAt(UdonBehaviour islands, string path)
        {
            var gates = (Component[])islands.GetProgramVariable("gates");
            int index = Array.FindIndex(gates, gate => gate != null && gate.gameObject == GameObject.Find(path));
            Assert.GreaterOrEqual(index, 0, "the map does not know " + path);
            return index;
        }

        private static string BeyondOf(UdonBehaviour islands, int gate)
        {
            int far = Value<int[]>(islands, "other")[gate];
            return far < 0 ? null : Value<string[]>(islands, "paths")[Value<int[]>(islands, "gateRoom")[far]];
        }

        private static void Type(string panel, string url)
        {
            var entry = GameObject.Find(panel + "/Screen/Entry").GetComponent<UnityEngine.UI.InputField>();
            entry.text = url;
            entry.onEndEdit.Invoke(url);
        }

        [UnityTest]
        public IEnumerator APanelIsFrozenAndBrokenAndItsGateGoesWhereItIsTold()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return APanelIsFrozenAndBrokenAndItsGateGoesWhereItIsToldPlayed();
        }

        private static IEnumerator APanelIsFrozenAndBrokenAndItsGateGoesWhereItIsToldPlayed()
        {
            const string gatePath = "World/Index/Gates/Gate N1", panel = gatePath + "/Panel";
            UdonBehaviour islands = Udon("World/Islands", "other"), chill = Check(panel + "/Chill"), check = Check(panel + "/Lock");
            int gate = GateAt(islands, gatePath);
            Assert.IsNull(BeyondOf(islands, gate), "the gate goes nowhere to begin with");
            Assert.IsFalse(Shown(panel + "/Screen"), "and its screen is shut away");

            GameObject blow = Loose(Centre(check), SkillTags.Damage, SkillTags.DamageBlunt);
            yield return Seconds(1f);
            Assert.AreNotEqual(SkillClock.Complete, State(check), "marble does not break for being hit");
            UnityEngine.Object.Destroy(blow);

            // With what is on the bench beyond the fire.
            const string bench = "World/Index/Tool Bench/";
            Touch(bench + "Creamsicle", chill);
            yield return Until(() => State(chill) == SkillClock.Complete, 6f);
            Assert.AreEqual(SkillClock.Complete, State(chill), "it freezes");
            Rest(bench + "Creamsicle");
            Touch(bench + "Mallet", check);
            yield return Until(() => State(check) == SkillClock.Complete, 3f);
            Assert.AreEqual(SkillClock.Complete, State(check), "frozen, it breaks");
            yield return Until(() => Shown(panel + "/Screen"), 2f);
            Assert.IsTrue(Shown(panel + "/Screen"));
            Assert.IsFalse(Shown(panel + "/Cover"));
            Rest(bench + "Mallet");

            // The secret room, which nothing in the world leads to.
            Type(panel, "https://wirenook.net/adam-carpenter/");
            yield return Until(() => BeyondOf(islands, gate) == "/adam-carpenter/", 10f);
            Assert.AreEqual("/adam-carpenter/", BeyondOf(islands, gate));
            Assert.AreEqual("https://wirenook.net/adam-carpenter/", GameObject.Find(gatePath + "/Url").GetComponent<UnityEngine.UI.Text>().text);
            Assert.Less(GameObject.Find("World/Notice of Seizure").transform.position.y, 100f, "the room has come down onto the map");
            yield return Until(() => !GameObject.Find(gatePath + "/Blocker").GetComponent<BoxCollider>().enabled, 2f);
            Assert.IsFalse(GameObject.Find(gatePath + "/Blocker").GetComponent<BoxCollider>().enabled, "and the way is open");

            // A page there is not.
            Type(panel, "https://wirenook.net/nowhere/");
            yield return Until(() => Shown(gatePath + "/Feeler"), 2f);
            Assert.IsTrue(Shown(gatePath + "/Feeler"), "it feels about for it");
            yield return Until(() => !Shown(gatePath + "/Feeler"), 8f);
            Assert.IsFalse(Shown(gatePath + "/Feeler"));
            Assert.AreEqual("/adam-carpenter/", BeyondOf(islands, gate), "and goes on going where it went");
        }

        [UnityTest]
        public IEnumerator TheStyleBenchMakesWhatItIsTold()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheStyleBenchMakesWhatItIsToldPlayed();
        }

        private static IEnumerator TheStyleBenchMakesWhatItIsToldPlayed()
        {
            const string bench = "World/Style/Bench";
            UdonBehaviour udon = Udon(bench, "set");
            var thing = GameObject.Find(bench + "/Shown/Thing").GetComponent<MeshFilter>();
            var skin = thing.GetComponent<MeshRenderer>();
            yield return null;
            Mesh knot = thing.sharedMesh;
            Assert.Greater(knot.vertexCount, 1000, "a knot, worked out");

            Bounds before = knot.bounds;
            Press(bench + "/Desk/Lobes More");
            yield return null;
            Assert.AreEqual(5, Value<int[]>(udon, "set")[3]);
            Assert.AreNotEqual(before, thing.sharedMesh.bounds, "with one more lobe it is another knot");

            Press(bench + "/Shape 2");
            Press(bench + "/Desk/Surface mosaic");
            Press(bench + "/Desk/Tint 4");
            for (int i = 0; i < 12; i++) Press(bench + "/Desk/Metal More");
            yield return null;
            Assert.AreNotEqual(knot, thing.sharedMesh, "and the rabbit is not a knot");
            Assert.AreEqual("mosaic", skin.material.GetTexture("_MainTex").name);
            Assert.AreEqual(1f, skin.material.GetFloat("_Metal"), 0.001f, "a number stops at its end");
        }

        [UnityTest]
        public IEnumerator TheFeedGoesFasterWhenShoved()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheFeedGoesFasterWhenShovedPlayed();
        }

        private static IEnumerator TheFeedGoesFasterWhenShovedPlayed()
        {
            const string solid = "World/Cohost/Feed/Solid";
            UdonBehaviour feed = Udon(solid, "extra");
            Assert.AreEqual(0f, Value<float>(feed, "extra"), "left alone, it only turns");
            for (int i = 0; i < 8; i++) Press(solid);
            yield return null;
            float fast = Value<float>(feed, "extra");
            Assert.That(fast, Is.GreaterThan(50f).And.LessThanOrEqualTo(70f), "eight shoves are as fast as it goes");
            yield return Seconds(2f);
            Assert.Less(Value<float>(feed, "extra"), fast * 0.75f, "and it slows down again");
        }

        [UnityTest]
        public IEnumerator OnlyWhatCanBeSeenIsDrawn()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return OnlyWhatCanBeSeenIsDrawnPlayed();
        }

        private static bool Drawn(string path)
        {
            return GameObject.Find(path).GetComponentsInChildren<Renderer>()
                .Any(renderer => renderer.enabled && renderer.GetComponentInParent<VRC.SDK3.Components.VRCPickup>() == null);
        }

        private static IEnumerator OnlyWhatCanBeSeenIsDrawnPlayed()
        {
            UdonBehaviour islands = Udon("World/Islands", "other");
            yield return Until(() => Value<int>(islands, "here") == 0, 3f);
            Assert.AreEqual(0, Value<int>(islands, "here"), "you arrive in the index");
            Assert.IsTrue(Drawn("World/Index"));
            Assert.IsFalse(Drawn("World/Blog"), "and the blog is round a corner");

            Transform gate = GameObject.Find("World/Index/Gates/Gate N2").transform;
            int way = -2 - GateAt(islands, "World/Index/Gates/Gate N2");
            Networking.LocalPlayer.TeleportTo(gate.position + gate.forward * 20f + Vector3.up * 0.1f, gate.rotation);
            yield return Until(() => Value<int>(islands, "here") <= -2, 3f);
            Assert.AreEqual(way, Value<int>(islands, "here"), "twenty metres out of the gate is the hall to the blog");
            Assert.IsFalse(Drawn("World/Index"), "from which no room can be seen");
            Assert.IsFalse(Drawn("World/Blog"));

            Transform blog = GameObject.Find("World/Blog").transform;
            Networking.LocalPlayer.TeleportTo(blog.position + new Vector3(0f, 0.1f, -6f), Quaternion.identity);
            yield return Until(() => Drawn("World/Blog"), 3f);
            Assert.IsTrue(Drawn("World/Blog"));
            Assert.IsFalse(Drawn("World/Index"));
        }

        [UnityTest]
        public IEnumerator WhatABrokenMainDoesAndThatItMends()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return WhatABrokenMainDoesAndThatItMendsPlayed();
        }

        private static IEnumerator WhatABrokenMainDoesAndThatItMendsPlayed()
        {
            const string url = "World/Index/Gates/Gate N2/Url";
            yield return Seconds(1f);
            Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector("_UdonFaults"), "everything runs to begin with");
            Assert.AreEqual("https://wirenook.net/blog/", GameObject.Find(url).GetComponent<UnityEngine.UI.Text>().text);

            GameObject water = Loose(Centre(Check("World/Power/Weakness")), SkillTags.Water);
            GameObject paint = Loose(Centre(Check("World/Translation/Weakness")), SkillTags.Dye);
            GameObject ice = Loose(Centre(Check("World/Water/Weakness")), SkillTags.Cold);
            GameObject hand = Loose(Centre(Check("World/Coherence/Weakness")), SkillTags.Hand);
            GameObject lunch = Loose(Centre(Check("World/Attention/Weakness")), SkillTags.ConsumableFood);
            yield return Until(() => Shader.GetGlobalVector("_UdonFaults") == Vector4.one && Shader.GetGlobalFloat("_UdonIncoherence") >= 1f, 12f);
            Assert.AreEqual(Vector4.one, Shader.GetGlobalVector("_UdonFaults"), "power, water, translation and attention are all cut off");
            Assert.AreEqual(1f, Shader.GetGlobalFloat("_UdonIncoherence"), "and nothing agrees with itself");
            Assert.AreEqual("https://wirenook.net/karni/", GameObject.Find(url).GetComponent<UnityEngine.UI.Text>().text, "untranslated");
            Assert.IsTrue(Shown("World/Power/Sparks"));
            foreach (GameObject each in new[] { water, paint, ice, hand, lunch }) UnityEngine.Object.Destroy(each);

            yield return Seconds(0.3f);
            GameObject master = Loose(Centre(Check("World/Translation/Weakness")), SkillTags.GameMaster);
            yield return Until(() => Shader.GetGlobalVector("_UdonFaults").z <= 0f, 10f);
            UnityEngine.Object.Destroy(master);
            Assert.AreEqual(0f, Shader.GetGlobalVector("_UdonFaults").z, "mended");
            Assert.AreEqual("https://wirenook.net/blog/", GameObject.Find(url).GetComponent<UnityEngine.UI.Text>().text);
        }

        // ---- helpers ----

        /// <summary>
        /// Whether the object at that path exists and is switched on. GameObject.Find is no use for
        /// this: given a path it also returns objects that are switched off.
        /// </summary>
        private static bool Shown(string path)
        {
            string[] parts = path.Split('/');
            GameObject root = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                .FirstOrDefault(candidate => candidate.name == parts[0]);
            if (root == null) return false;
            Transform found = parts.Length == 1 ? root.transform : root.transform.Find(string.Join("/", parts.Skip(1)));
            return found != null && found.gameObject.activeInHierarchy;
        }

        /// <summary>The UdonBehaviour of the SkillCheck on that object (it may carry other behaviours too).</summary>
        private static UdonBehaviour Check(string path)
        {
            GameObject found = GameObject.Find(path);
            Assert.IsNotNull(found, "no object at " + path);
            UdonBehaviour check = found.GetComponents<UdonBehaviour>()
                .FirstOrDefault(udon => udon.TryGetProgramVariable("groupMasks", out object _));
            Assert.IsNotNull(check, "no skill check on " + path);
            return check;
        }

        private static float Progress(UdonBehaviour check)
        {
            return (float)check.GetProgramVariable("progress");
        }

        private static int State(UdonBehaviour check)
        {
            return (int)check.GetProgramVariable("state");
        }

        private static int Contacts(UdonBehaviour check)
        {
            return (int)check.GetProgramVariable("_count");
        }

        /// <summary>The middle of a check's receiver, in the world.</summary>
        private static Vector3 Centre(UdonBehaviour check)
        {
            var receiver = check.GetComponent<VRCContactReceiver>();
            return receiver == null ? check.transform.position : receiver.transform.TransformPoint(receiver.position);
        }

        private static readonly Dictionary<string, Vector3> Rests = new Dictionary<string, Vector3>();

        /// <summary>Carries a tool so that its sender (the child of that name) is at the middle of a check.</summary>
        private static void Touch(string tool, UdonBehaviour check, string tip = "Tip", Vector3 offset = default)
        {
            Touch(tool, Centre(check) + offset, tip);
        }

        private static void Touch(string tool, Vector3 point, string tip = "Tip")
        {
            GameObject held = GameObject.Find(tool);
            Assert.IsNotNull(held, "no tool at " + tool);
            if (!Rests.ContainsKey(tool)) Rests[tool] = held.transform.position;
            Transform end = held.transform.Find(tip);
            Assert.IsNotNull(end, $"{tool} has no {tip}");
            held.transform.position += point - end.position;
        }

        /// <summary>Puts a tool back where it was.</summary>
        private static void Rest(string tool)
        {
            GameObject.Find(tool).transform.position = Rests[tool];
        }

        /// <summary>A contact sender of the world's own, belonging to nobody, at that place.</summary>
        private static GameObject Loose(Vector3 position, params string[] tags)
        {
            var holder = new GameObject("Loose " + string.Join(" ", tags));
            holder.transform.position = position;
            var sender = holder.AddComponent<VRCContactSender>();
            sender.shapeType = ContactBase.ShapeType.Sphere;
            sender.radius = 0.15f;
            sender.collisionTags = new List<string>(tags);
            sender.contentTypes = DynamicsUsageFlags.Everything;
            return holder;
        }

        /// <summary>Presses something the way ClientSim does when the player aims at it and uses it.</summary>
        private static void Press(string path)
        {
            GameObject found = GameObject.Find(path);
            Assert.IsNotNull(found, "no object at " + path);
            var interactable = found.GetComponent<IClientSimInteractable>();
            Assert.IsNotNull(interactable, path + " cannot be interacted with");
            Assert.IsTrue(interactable.CanInteract());
            interactable.Interact();
        }

        private static IEnumerator WaitForClientSim()
        {
            Rests.Clear();
            float deadline = Time.realtimeSinceStartup + ReadyTimeout;
            while (!(ClientSimMain.HasInstance() && Utilities.IsValid(Networking.LocalPlayer) && Networking.IsNetworkSettled))
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "ClientSim did not become ready");
                yield return null;
            }

            // ClientSim releases Udon once it is ready; Start runs on the frame after.
            int until = Time.frameCount + 3;
            while (Time.frameCount < until) yield return null;
        }

        /// <summary>Waits until something is true, or for that many seconds, whichever comes first. Assert afterwards.</summary>
        private static IEnumerator Until(Func<bool> condition, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        }

        private static IEnumerator Seconds(float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < deadline) yield return null;
        }
    }
}
