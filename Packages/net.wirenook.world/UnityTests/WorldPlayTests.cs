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
        public IEnumerator TheLocalPlayerSpawnsOnThePlaza()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheLocalPlayerSpawnsOnThePlazaPlayed();
        }

        private static IEnumerator TheLocalPlayerSpawnsOnThePlazaPlayed()
        {
            VRCPlayerApi player = Networking.LocalPlayer;
            Assert.IsTrue(player.isLocal);
            Assert.IsTrue(player.isMaster, "alone in the instance, the local player is its master");

            Vector3 spawn = GameObject.Find("World/Hub/Spawn").transform.position;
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
        }

        // ---- a check, and what is sent about it ----

        [UnityTest]
        public IEnumerator ACheckFillsUnderFireAndAnyoneCanWorkOutWhereItIs()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return ACheckFillsUnderFireAndAnyoneCanWorkOutWhereItIsPlayed();
        }

        private static IEnumerator ACheckFillsUnderFireAndAnyoneCanWorkOutWhereItIsPlayed()
        {
            yield return LightTorch(Torch);
            UdonBehaviour brazier = Check("World/Dungeon/Brazier West");
            Assert.AreEqual(SkillClock.Idle, State(brazier));
            Assert.IsFalse(Shown("World/Dungeon/Brazier West/Flame/Outer"), "an unlit brazier shows no flame");

            Touch(Torch, brazier, Flame);
            yield return Until(() => State(brazier) == SkillClock.Advancing, 2f);
            Assert.AreEqual(SkillClock.Advancing, State(brazier), "fire in the dish and it starts to fill");

            // What the owner sent is four values; a client that has only those gets the same answer.
            float rate = (float)brazier.GetProgramVariable("_rate");
            Assert.AreEqual(1f / 1.5f, rate, 0.001f, "it was sent the advancing rate");
            float sent = (float)brazier.GetProgramVariable("_progress");
            double stamp = (double)brazier.GetProgramVariable("_stamp");
            float worked = SkillClock.Extrapolate(sent, rate, stamp, Networking.GetServerTimeInSeconds());
            Assert.AreEqual(Progress(brazier), worked, 0.05f, "progress worked out from what was sent is the progress the check shows");

            yield return Until(() => State(brazier) == SkillClock.Complete, 4f);
            Assert.AreEqual(SkillClock.Complete, State(brazier));
            Assert.AreEqual(1f, Progress(brazier), 0.0001f);
            Assert.AreEqual(0f, (float)brazier.GetProgramVariable("_rate"), 0.0001f, "arrived, the owner sent once more: full, not moving");
            Assert.IsTrue(GameObject.Find("World/Dungeon/Brazier West/Flame/Outer").activeInHierarchy, "a lit brazier shows its flame");

            // This one is not latched and does not keep: take the fire away and it dies.
            Rest(Torch);
            yield return Until(() => State(brazier) == SkillClock.Idle, 4f);
            Assert.AreEqual(SkillClock.Idle, State(brazier), "left alone it goes out");
            Assert.AreEqual(0f, Progress(brazier), 0.0001f);
        }

        [UnityTest]
        public IEnumerator ColdBeatsFire()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return ColdBeatsFirePlayed();
        }

        private static IEnumerator ColdBeatsFirePlayed()
        {
            yield return LightTorch(Torch);
            UdonBehaviour thaw = Check("World/Dungeon/Thaw/Check");
            Touch(Torch, thaw, Flame);
            yield return Until(() => Progress(thaw) > 0.1f, 4f);
            Assert.AreEqual(SkillClock.Advancing, State(thaw));

            // Both at once: the cancelling tag wins.
            // Held to one side, out of reach of the torch: cold at the torch would put it out.
            Touch(Lolly, thaw, "Tip", Vector3.right * 0.4f);
            yield return Until(() => State(thaw) == SkillClock.Regressing, 2f);
            Assert.AreEqual(SkillClock.Regressing, State(thaw), "with fire and cold both on it, it goes backwards");
            Assert.AreEqual(-0.5f, (float)thaw.GetProgramVariable("_rate"), 0.001f, "at the cancelling rate");

            Rest(Lolly);
            yield return Until(() => State(thaw) == SkillClock.Advancing, 2f);
            Assert.AreEqual(SkillClock.Advancing, State(thaw), "the cold gone, the fire carries on");
        }

        // ---- the dungeon ----

        [UnityTest]
        public IEnumerator ThePlanksBurnAndStayBurnt()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return ThePlanksBurnAndStayBurntPlayed();
        }

        private static IEnumerator ThePlanksBurnAndStayBurntPlayed()
        {
            yield return LightTorch(Torch);
            UdonBehaviour planks = Check("World/Dungeon/Planks");
            Assert.IsTrue(GameObject.Find("World/Dungeon/Planks/Blocker").activeInHierarchy, "the door is boarded up");

            Touch(Torch, planks, Flame);
            yield return Until(() => State(planks) == SkillClock.Complete, 8f);
            Assert.AreEqual(SkillClock.Complete, State(planks), "five seconds of fire and they are gone");
            Assert.IsFalse(Shown("World/Dungeon/Planks/Blocker"), "nothing blocks the door");
            Assert.IsFalse(Shown("World/Dungeon/Planks/Boards"), "no boards are shown");
            Assert.IsTrue(Shown("World/Dungeon/Planks/Ash"), "ash is");
            Assert.AreEqual(true, planks.GetProgramVariable("_latched"));

            Rest(Torch);
            Touch(Can, planks);
            yield return Seconds(1f);
            Assert.AreEqual(SkillClock.Complete, State(planks), "burnt is burnt: neither taking the fire away nor water brings them back");
        }

        [UnityTest]
        public IEnumerator TheMasterKeySolvesAndUnsolves()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheMasterKeySolvesAndUnsolvesPlayed();
        }

        private static IEnumerator TheMasterKeySolvesAndUnsolvesPlayed()
        {
            UdonBehaviour planks = Check("World/Dungeon/Planks");
            Touch("World/Master Key", planks);
            yield return Until(() => State(planks) == SkillClock.Complete, 2f);
            Assert.AreEqual(SkillClock.Complete, State(planks), "one touch of the key and the check is complete");

            Rest("World/Master Key");
            yield return Until(() => Contacts(planks) == 0, 2f);
            Touch("World/Master Key", planks);
            yield return Until(() => State(planks) != SkillClock.Complete, 2f);
            Assert.AreEqual(SkillClock.Idle, State(planks), "a second touch undoes it");
            Assert.AreEqual(0f, Progress(planks), 0.0001f);
            yield return Until(() => Shown("World/Dungeon/Planks/Blocker"), 1f);
            Assert.IsTrue(Shown("World/Dungeon/Planks/Blocker"), "and the door is boarded up again");
        }

        [UnityTest]
        public IEnumerator TwoBraziersMustBurnAtOnce()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TwoBraziersMustBurnAtOncePlayed();
        }

        private static IEnumerator TwoBraziersMustBurnAtOncePlayed()
        {
            yield return LightTorch(Torch);
            UdonBehaviour west = Check("World/Dungeon/Brazier West");
            UdonBehaviour east = Check("World/Dungeon/Brazier East");
            UdonBehaviour twin = Check("World/Dungeon/Twin");

            Touch(Torch, west, Flame);
            yield return Until(() => State(west) == SkillClock.Complete, 4f);
            yield return Seconds(0.5f);
            Assert.AreEqual(SkillClock.Complete, State(west));
            Assert.AreNotEqual(SkillClock.Complete, State(twin), "one brazier is not both");

            // A second flame, as a second person would bring.
            GameObject flame = Loose(Centre(east), SkillTags.Fire);
            yield return Until(() => State(twin) == SkillClock.Complete, 4f);
            Assert.AreEqual(SkillClock.Complete, State(twin), "both alight at the same moment");

            Rest(Torch);
            UnityEngine.Object.Destroy(flame);
            yield return Until(() => State(west) == SkillClock.Idle && State(east) == SkillClock.Idle, 5f);
            Assert.AreEqual(SkillClock.Idle, State(west), "the braziers go out again");
            Assert.AreEqual(SkillClock.Complete, State(twin), "but that they once both burned is kept");
        }

        [UnityTest]
        public IEnumerator ThreeMustStandInTheRing()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return ThreeMustStandInTheRingPlayed();
        }

        private static IEnumerator ThreeMustStandInTheRingPlayed()
        {
            UdonBehaviour ring = Check("World/Dungeon/Ring/Check");
            Loose(Centre(ring) + Vector3.left * 0.5f, SkillTags.Torso);
            Loose(Centre(ring) + Vector3.right * 0.5f, SkillTags.Torso);
            yield return Until(() => Contacts(ring) == 2, 2f);
            yield return Seconds(1f);
            Assert.AreEqual(2, Contacts(ring));
            Assert.AreEqual(0f, Progress(ring), 0.0001f, "two is not three");

            // The scarecrow stands in for the third.
            Touch("World/Dungeon/Scarecrow", ring, "Torso");
            yield return Until(() => State(ring) == SkillClock.Complete, 6f);
            Assert.AreEqual(SkillClock.Complete, State(ring), "three torsos for three seconds");
        }

        [UnityTest]
        public IEnumerator RepairTakesTwoTagsFromTwoSources()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return RepairTakesTwoTagsFromTwoSourcesPlayed();
        }

        private static IEnumerator RepairTakesTwoTagsFromTwoSourcesPlayed()
        {
            UdonBehaviour repair = Check("World/Dungeon/Gizmo/Check");

            // One thing carrying both tags is one source: not enough.
            GameObject both = Loose(Centre(repair), SkillTags.Technician, SkillTags.Wind);
            yield return Until(() => Contacts(repair) == 1, 2f);
            yield return Seconds(0.5f);
            Assert.AreEqual(0f, Progress(repair), 0.0001f, "a technician who also fans is still one pair of hands");
            UnityEngine.Object.Destroy(both);
            yield return Until(() => Contacts(repair) == 0, 3f);

            Touch(Wrench, repair);
            yield return Until(() => Contacts(repair) == 1, 2f);
            yield return Seconds(0.5f);
            Assert.AreEqual(0f, Progress(repair), 0.0001f, "the wrench alone does nothing: it runs hot");

            Touch(Fan, repair);
            yield return Until(() => State(repair) == SkillClock.Advancing, 2f);
            Assert.AreEqual(SkillClock.Advancing, State(repair), "wrench and fan together, from two sources");
            Assert.AreEqual(1f / 8f, (float)repair.GetProgramVariable("_rate"), 0.001f);
        }

        [UnityTest]
        public IEnumerator NearerTheMiddleIsFaster()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return NearerTheMiddleIsFasterPlayed();
        }

        private static IEnumerator NearerTheMiddleIsFasterPlayed()
        {
            UdonBehaviour steady = Check("World/Dungeon/Lock/Check");
            Touch(Wrench, steady);
            yield return Until(() => State(steady) == SkillClock.Advancing, 2f);
            yield return Seconds(0.5f);
            float middle = (float)steady.GetProgramVariable("_rate");
            Assert.AreEqual(1f / 5f, middle, 0.001f, "dead centre earns the whole rate");

            // Off to the side but still touching: the receiver is 0.2 across, the wrench's tip 0.12.
            Touch(Wrench, steady, "Tip", Vector3.right * 0.22f);
            yield return Seconds(0.8f);
            float edge = (float)steady.GetProgramVariable("_rate");
            Debug.Log($"[test] steady: rate {middle} at the centre, {edge} at 0.22 m out");
            Assert.Less(edge, middle, "towards the edge it slows");
        }

        [UnityTest]
        public IEnumerator TheCrucibleMustBeHeldInItsBand()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheCrucibleMustBeHeldInItsBandPlayed();
        }

        private static IEnumerator TheCrucibleMustBeHeldInItsBandPlayed()
        {
            yield return LightTorch(Torch);
            UdonBehaviour heat = Check("World/Dungeon/Crucible/Heat");
            UdonBehaviour temper = Check("World/Dungeon/Crucible/Temper");

            // Overshoot: straight through the band and out of the top of it.
            Touch(Torch, heat, Flame);
            yield return Until(() => Progress(heat) > 0.9f, 8f);
            Assert.Greater(Progress(heat), 0.9f);
            yield return Seconds(0.3f);
            Assert.Less(Progress(temper), 1f, "passing through the band on the way up is not holding it there");
            Rest(Torch);
            yield return Until(() => Progress(heat) < 0.8f, 4f);

            // Now do it properly: feed it when it sinks towards the lower mark, starve it near the upper.
            float deadline = Time.realtimeSinceStartup + 12f;
            bool feeding = false;
            while (State(temper) != SkillClock.Complete && Time.realtimeSinceStartup < deadline)
            {
                float now = Progress(heat);
                if (!feeding && now < 0.62f)
                {
                    Touch(Torch, heat, Flame);
                    feeding = true;
                }
                else if (feeding && now > 0.72f)
                {
                    Rest(Torch);
                    feeding = false;
                }
                yield return null;
            }

            Assert.AreEqual(SkillClock.Complete, State(temper), "four seconds between the marks");
            yield return Until(() => Shown("World/Dungeon/Crucible/Gem"), 1f);
            Assert.IsTrue(Shown("World/Dungeon/Crucible/Gem"));
        }

        [UnityTest]
        public IEnumerator TheInnerDoorRisesWhenAllThreeAreDoneAndTheLeverStartsOver()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheInnerDoorRisesWhenAllThreeAreDoneAndTheLeverStartsOverPlayed();
        }

        private static IEnumerator TheInnerDoorRisesWhenAllThreeAreDoneAndTheLeverStartsOverPlayed()
        {
            UdonBehaviour door = Check("World/Dungeon/Inner Door/Check");
            Transform slab = GameObject.Find("World/Dungeon/Inner Door/Slab").transform;
            string[] puzzles = { "World/Dungeon/Thaw/Check", "World/Dungeon/Crucible/Temper", "World/Dungeon/Lock/Check" };

            for (int i = 0; i < puzzles.Length; i++)
            {
                Assert.AreNotEqual(SkillClock.Complete, State(door), $"with {i} of three done the door stays shut");
                Assert.IsFalse(Shown("World/Dungeon/Inner Door/Lamp " + i));
                UdonBehaviour puzzle = Check(puzzles[i]);
                Touch("World/Master Key", puzzle);
                yield return Until(() => State(puzzle) == SkillClock.Complete, 2f);
                Assert.AreEqual(SkillClock.Complete, State(puzzle));
                Rest("World/Master Key");
                yield return Until(() => Shown("World/Dungeon/Inner Door/Lamp " + i), 1f);
                Assert.IsTrue(Shown("World/Dungeon/Inner Door/Lamp " + i), "its lamp over the door lights");
            }

            yield return Until(() => State(door) == SkillClock.Complete, 2f);
            Assert.AreEqual(SkillClock.Complete, State(door), "all three done: the door's own check completes, moved by no contact");
            yield return Until(() => slab.localPosition.y > 4f, 8f);
            Assert.Greater(slab.localPosition.y, 4f, "and the slab rises out of the way");

            // The lever in the vault puts everything back.
            Press("World/Dungeon/Reset Lever");
            yield return Until(() => State(door) == SkillClock.Idle, 2f);
            Assert.AreEqual(SkillClock.Idle, State(door));
            Assert.AreEqual(0f, Progress(door), 0.0001f, "the door did not start again from what the puzzles were a moment before");
            Assert.AreEqual(0f, Progress(Check(puzzles[0])), 0.0001f);
            yield return Until(() => slab.localPosition.y < 1.5f, 8f);
            Assert.Less(slab.localPosition.y, 1.5f, "the door comes down again");
        }

        [UnityTest]
        public IEnumerator TheLanternsLightOnlySmallestFirst()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheLanternsLightOnlySmallestFirstPlayed();
        }

        private static IEnumerator TheLanternsLightOnlySmallestFirstPlayed()
        {
            yield return LightTorch(Torch);
            UdonBehaviour small = Check("World/Dungeon/Lantern Small/Check");
            UdonBehaviour middle = Check("World/Dungeon/Lantern Middle/Check");
            UdonBehaviour large = Check("World/Dungeon/Lantern Large/Check");

            // Out of order: fire on the largest does nothing at all.
            Touch(Torch, large, Flame);
            yield return Until(() => Contacts(large) == 1, 2f);
            yield return Seconds(1f);
            Assert.AreEqual(0f, Progress(large), 0.0001f, "the largest lantern does not take while the others are dark");
            Assert.IsFalse(Shown("World/Dungeon/Lantern Large/Light"));

            // The hint that says so is under dust until wind has been at it.
            UdonBehaviour dust = Check("World/Dungeon/Dust");
            Assert.IsTrue(Shown("World/Dungeon/Dust/Cover"), "the niche starts under the dust");
            Touch(Fan, dust);
            yield return Until(() => State(dust) == SkillClock.Complete, 4f);
            Rest(Fan);
            yield return Until(() => !Shown("World/Dungeon/Dust/Cover"), 1f);
            Assert.IsFalse(Shown("World/Dungeon/Dust/Cover"), "the fan blows the dust off it");

            UdonBehaviour[] order = { small, middle, large };
            string[] lights = { "Lantern Small", "Lantern Middle", "Lantern Large" };
            for (int i = 0; i < order.Length; i++)
            {
                UdonBehaviour lantern = order[i];
                Touch(Torch, lantern, Flame);
                yield return Until(() => State(lantern) == SkillClock.Complete, 4f);
                Assert.AreEqual(SkillClock.Complete, State(lantern), lights[i] + " lights in its turn");
                yield return Until(() => Shown("World/Dungeon/" + lights[i] + "/Light"), 1f);
                Assert.IsTrue(Shown("World/Dungeon/" + lights[i] + "/Light"), "and shows its flame");
            }

            Rest(Torch);
            yield return Seconds(0.5f);
            Assert.AreEqual(SkillClock.Complete, State(small), "once lit they stay lit");
        }

        [UnityTest]
        public IEnumerator TheHoardOpensWhenTheBeanstalkIsGrownAndTheLanternsBurn()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheHoardOpensWhenTheBeanstalkIsGrownAndTheLanternsBurnPlayed();
        }

        private static IEnumerator TheHoardOpensWhenTheBeanstalkIsGrownAndTheLanternsBurnPlayed()
        {
            UdonBehaviour sprout = Check("World/Dungeon/Garden/Sprout");
            UdonBehaviour door = Check("World/Dungeon/Hoard Door/Check");
            Transform vine = GameObject.Find("World/Dungeon/Garden/Stalk/Vine").transform;
            Transform slab = GameObject.Find("World/Dungeon/Hoard Door/Slab").transform;
            Transform lid = GameObject.Find("World/Dungeon/Chest/Hinge/Lid").transform;
            Assert.Less(vine.localScale.y, 0.1f, "the beanstalk starts as a shoot");

            // Water grows it; fire burns it back faster than water grew it.
            Touch(Can, sprout);
            yield return Until(() => Progress(sprout) > 0.3f, 4f);
            Assert.Greater(Progress(sprout), 0.3f, "water grows the beanstalk");
            Assert.Greater(vine.localScale.y, 0.2f, "and it is seen growing");
            float grown = Progress(sprout);
            GameObject flame = Loose(Centre(sprout), SkillTags.Fire);
            yield return Until(() => Progress(sprout) < grown - 0.15f, 2f);
            Assert.Less(Progress(sprout), grown - 0.15f, "fire burns it back although the water is still there");
            UnityEngine.Object.Destroy(flame);

            yield return Until(() => State(sprout) == SkillClock.Complete, 9f);
            Assert.AreEqual(SkillClock.Complete, State(sprout), "watered for long enough, it is grown");
            Rest(Can);
            yield return Until(() => Shown("World/Dungeon/Garden/Stalk/Bud"), 1f);
            Assert.IsTrue(Shown("World/Dungeon/Garden/Stalk/Bud"), "and bears its fruit");
            yield return Until(() => Shown("World/Dungeon/Hoard Door/Lamp 0"), 1f);
            Assert.IsTrue(Shown("World/Dungeon/Hoard Door/Lamp 0"), "the first lamp over the hidden door lights");
            Assert.AreNotEqual(SkillClock.Complete, State(door), "one of two does not open it");

            UdonBehaviour last = Check("World/Dungeon/Lantern Large/Check");
            Touch("World/Master Key", last);
            yield return Until(() => State(last) == SkillClock.Complete, 2f);
            Rest("World/Master Key");
            yield return Until(() => State(door) == SkillClock.Complete, 2f);
            Assert.AreEqual(SkillClock.Complete, State(door), "the garden and the lanterns together open the hoard");
            yield return Until(() => slab.localPosition.y > 4f && lid.localEulerAngles.x > 60f, 8f);
            Assert.Greater(slab.localPosition.y, 4f, "the slab of wall rises");
            Assert.Greater(lid.localEulerAngles.x, 60f, "and the chest behind it opens");
        }

        [UnityTest]
        public IEnumerator TheCrownFromTheHoardCrownsTheBunny()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheCrownFromTheHoardCrownsTheBunnyPlayed();
        }

        private static IEnumerator TheCrownFromTheHoardCrownsTheBunnyPlayed()
        {
            yield return LightTorch(Torch);
            UdonBehaviour crowning = Check("World/Hub/Stanford Bunny/Crowning");
            Assert.IsFalse(Shown("World/Hub/Stanford Bunny/Crowned"), "he starts bare-headed");

            // A torch is not a crown.
            Touch(Torch, crowning, Flame);
            yield return Seconds(1f);
            Assert.AreEqual(0f, Progress(crowning), 0.0001f);
            Rest(Torch);

            Touch("World/Dungeon/Crown", crowning, "Jewel");
            yield return Until(() => State(crowning) == SkillClock.Complete, 3f);
            Assert.AreEqual(SkillClock.Complete, State(crowning), "the crown held up to him is his");
            Rest("World/Dungeon/Crown");
            yield return Until(() => Shown("World/Hub/Stanford Bunny/Crowned"), 1f);
            Assert.IsTrue(Shown("World/Hub/Stanford Bunny/Crowned"), "and he wears one from then on");
        }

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
            GameObject seat = GameObject.Find("World/Camp/Log 0/Seat 0");
            Assert.IsNotNull(seat, "no seat on the first log");
            var station = seat.GetComponent<VRC.SDK3.Components.VRCStation>();
            Assert.IsNotNull(station, "a seat is a station");
            Vector3 before = Networking.LocalPlayer.GetPosition();
            Assert.Greater(Vector3.Distance(before, seat.transform.position), 5f, "the player starts on the plaza, not by the fire");

            Press("World/Camp/Log 0/Seat 0");
            yield return Until(() => Vector3.Distance(Networking.LocalPlayer.GetPosition(), seat.transform.position) < 1f, 3f);
            Assert.Less(Vector3.Distance(Networking.LocalPlayer.GetPosition(), seat.transform.position), 1f, "using it puts the player on the log");

            var heat = GameObject.Find("World/Camp/Heat").GetComponent<VRCContactSender>();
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
            foreach (string mirror in new[] { "World/Avatar Hall/", "World/Light Rooms/Mirror Hall/" })
            {
                Assert.IsFalse(Shown(mirror + "Mirror"), "a mirror starts off: it draws the world twice");
                Press(mirror + "Mirror Switch");
                yield return Until(() => Shown(mirror + "Mirror"), 1f);
                Assert.IsTrue(Shown(mirror + "Mirror"), "its switch turns it on");

                // It is seen from its -Z side, so that side has to be the one people stand on.
                Transform glass = GameObject.Find(mirror + "Mirror").transform;
                Vector3 stood = mirror.StartsWith("World/Avatar Hall", StringComparison.Ordinal)
                    ? glass.position + Vector3.right * 4f
                    : glass.parent.position;
                Assert.Less(Vector3.Dot(glass.forward, stood - glass.position), 0f, "the mirror faces where people stand");
                Press(mirror + "Mirror Switch");
                yield return Until(() => !Shown(mirror + "Mirror"), 1f);
                Assert.IsFalse(Shown(mirror + "Mirror"), "and off again");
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
            // A bed for out of doors and one for the dungeon, the campfire, and a torch: each a loop
            // that is playing, each with VRChat's own settings beside it and no gain added.
            string[] beds = { "World/Wilds/Night", "World/Dungeon/Air", "World/Camp/Crackle", "World/Dungeon/Front Torch West/Crackle", "World/Wilds/Night West", "World/Wilds/Night East" };
            foreach (string path in beds)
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
            }

            // A bed comes from nowhere; a fire comes from the fire.
            Assert.IsFalse(GameObject.Find(beds[0]).GetComponent<VRC.SDK3.Components.VRCSpatialAudioSource>().EnableSpatialization);
            Assert.IsTrue(GameObject.Find(beds[2]).GetComponent<VRC.SDK3.Components.VRCSpatialAudioSource>().EnableSpatialization);

            // The three beds of crickets are three lengths, so together they take minutes to repeat.
            float[] lengths = new[] { 0, 4, 5 }.Select(index => GameObject.Find(beds[index]).GetComponent<AudioSource>().clip.length).ToArray();
            Assert.Greater(Mathf.Abs(lengths[0] - lengths[1]), 0.15f);
            Assert.Greater(Mathf.Abs(lengths[0] - lengths[2]), 0.15f);
            Assert.Greater(Mathf.Abs(lengths[1] - lengths[2]), 0.15f);
        }

        [UnityTest]
        public IEnumerator TheYardFitsThePiecesItIsFor()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheYardFitsThePiecesItIsForPlayed();
        }

        private static IEnumerator TheYardFitsThePiecesItIsForPlayed()
        {
            yield return Seconds(0.3f);
            Vector3 yard = GameObject.Find("World/Yard").transform.position;
            float Floor(float x, float z)
            {
                // What a game master pointing down at that spot would hit, as a height.
                bool hit = Physics.Raycast(yard + new Vector3(x, 3.2f, z), Vector3.down, out RaycastHit found, 4f, ~0, QueryTriggerInteraction.Ignore);
                Assert.IsTrue(hit, $"nothing to set a piece down on at {x}, {z}");
                return found.point.y;
            }

            // The pendulum: floor under the beam, and the beam's underside just above its housing (3.34 m).
            Assert.AreEqual(0.06f, Floor(7f, 4.4f), 0.02f, "the walkway under the beam is plain floor");
            Assert.IsTrue(Physics.Raycast(yard + new Vector3(7f, 1f, 4.4f), Vector3.up, out RaycastHit beam, 5f, ~0, QueryTriggerInteraction.Ignore), "there is a beam over the walkway");
            Assert.That(beam.point.y, Is.InRange(3.34f, 3.45f), "the beam's underside is where the pendulum's housing ends");
            // Its blade reaches 1.6 m to either side at about a metre up: nothing stands in that sweep.
            Assert.IsFalse(Physics.Raycast(yard + new Vector3(5.3f, 1.2f, 4.4f), Vector3.right, 3.4f, ~0, QueryTriggerInteraction.Ignore), "nothing is in the blade's way");
            Assert.AreEqual(0.5f, Floor(5.3f, 4.4f), 0.03f, "beside the walkway is a block the blade passes over");

            // The barricade is 2.1 m wide: the lane's mouth is a gap of 2.2 m in a wall.
            Assert.IsTrue(Physics.Raycast(yard + new Vector3(7f, 1f, 0.4f), Vector3.left, out RaycastHit west, 3f), "the lane's mouth has a wall to the west");
            Assert.IsTrue(Physics.Raycast(yard + new Vector3(7f, 1f, 0.4f), Vector3.right, out RaycastHit east, 3f), "and one to the east");
            Assert.AreEqual(2.2f, east.point.x - west.point.x, 0.02f, "the gap is the barricade's width and a little");

            // The chest's plinth, the key's ledge out of sight of it, and the rift's bay with room all round.
            Assert.AreEqual(0.6f, Floor(7f, 8.6f), 0.02f, "the chest has a plinth");
            Assert.AreEqual(0.8f, Floor(3.5f, 8.9f), 0.02f, "the key has a ledge");
            Assert.IsTrue(Physics.Linecast(yard + new Vector3(3.5f, 1f, 8.9f), yard + new Vector3(7f, 1f, 8.6f)), "which cannot be seen from the chest");
            Assert.IsTrue(Physics.Linecast(yard + new Vector3(3.5f, 1f, 8.9f), yard + new Vector3(1.2f, 1.6f, -4.6f)), "nor from the dais");
            var bay = new Vector3(-6.55f, 1.45f, 7f);
            foreach (Vector3 way in new[] { Vector3.left, Vector3.right, Vector3.forward })
                Assert.IsFalse(Physics.Raycast(yard + bay, way, 2.2f, ~0, QueryTriggerInteraction.Ignore), "the rift has two metres clear to " + way);
            Assert.IsTrue(Physics.Raycast(yard + bay, Vector3.up, 2.2f), "and a roof over it");

            // The table seats six.
            Assert.AreEqual(6, GameObject.Find("World/Yard/Table").GetComponentsInChildren<VRC.SDK3.Components.VRCStation>().Length);
        }

        [UnityTest]
        public IEnumerator TheCrackedWallComesDownUnderAMallet()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheCrackedWallComesDownUnderAMalletPlayed();
        }

        private static IEnumerator TheCrackedWallComesDownUnderAMalletPlayed()
        {
            yield return LightTorch(Torch);
            UdonBehaviour wall = Check("World/Dungeon/Cracked Wall/Check");
            Assert.IsTrue(Shown("World/Dungeon/Cracked Wall/Whole/Slab"), "the wall starts standing");

            // Fire is not force.
            Touch(Torch, wall, Flame);
            yield return Seconds(1f);
            Assert.AreEqual(0f, Progress(wall), 0.0001f);
            Rest(Torch);

            // A blow, a rest, another: what was done stays done in between.
            Touch(Mallet, wall);
            yield return Until(() => Progress(wall) > 0.3f, 3f);
            Rest(Mallet);
            yield return Seconds(0.6f);
            float held = Progress(wall);
            Assert.Greater(held, 0.3f, "the wall keeps its damage between blows");
            Touch(Mallet, wall);
            yield return Until(() => State(wall) == SkillClock.Complete, 5f);
            Assert.AreEqual(SkillClock.Complete, State(wall), "three seconds of mallet in all and it is through");
            Rest(Mallet);
            yield return Until(() => !Shown("World/Dungeon/Cracked Wall/Whole/Slab"), 1f);
            Assert.IsFalse(Shown("World/Dungeon/Cracked Wall/Whole/Slab"), "the wall is gone");
            Assert.IsTrue(Shown("World/Dungeon/Cracked Wall/Fallen"), "and lies in pieces");

            // Behind it: a second flame, which is what two people need for the braziers.
            UdonBehaviour east = Check("World/Dungeon/Brazier East");
            yield return LightTorch(Spare);
            Touch(Spare, east, Flame);
            yield return Until(() => State(east) == SkillClock.Complete, 4f);
            Assert.AreEqual(SkillClock.Complete, State(east), "the spare torch lights a brazier");
        }

        // ---- the rest of the world ----

        [UnityTest]
        public IEnumerator ThePattyCooksOnlyOverLitCoals()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return ThePattyCooksOnlyOverLitCoalsPlayed();
        }

        private static IEnumerator ThePattyCooksOnlyOverLitCoalsPlayed()
        {
            yield return LightTorch(Torch);
            UdonBehaviour coals = Check("World/Grill/Hearth");
            UdonBehaviour patty = Check("World/Grill/Patty");
            yield return Seconds(0.5f);
            Assert.AreEqual(0f, Progress(patty), 0.0001f, "on cold coals nothing cooks");
            Assert.IsTrue(Shown("World/Grill/Patty/Raw"));

            Touch(Torch, coals, Flame);
            yield return Until(() => State(coals) == SkillClock.Complete, 4f);
            Rest(Torch);
            yield return Until(() => State(patty) == SkillClock.Advancing, 2f);
            Assert.AreEqual(SkillClock.Complete, State(coals), "once lit the coals stay lit by themselves");
            Assert.AreEqual(1f / GrillRules.SecondsToCharcoal, (float)patty.GetProgramVariable("_rate"), 0.0001f, "and the patty cooks, touched by nobody");

            Touch(Can, coals);
            yield return Until(() => State(patty) != SkillClock.Advancing, 4f);
            Assert.AreNotEqual(SkillClock.Complete, State(coals), "water puts the coals out");
            Assert.AreEqual(0f, (float)patty.GetProgramVariable("_rate"), 0.0001f, "and the patty stops where it was");
            Assert.Greater(Progress(patty), 0f);
        }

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
            UdonBehaviour dummy = Check("World/Contact Lab/Range/Dummy/Body/Feeler");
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
            Transform plate = GameObject.Find("World/Contact Lab/Board/Plate").transform;
            Assert.IsFalse(Shown("World/Contact Lab/Board/Lamp Fire"), "nothing touching, nothing lit");

            Touch(Torch, plate.position, Flame);
            yield return Until(() => Shown("World/Contact Lab/Board/Lamp Fire"), 2f);
            Assert.IsTrue(Shown("World/Contact Lab/Board/Lamp Fire"));
            Assert.IsTrue(Shown("World/Contact Lab/Board/Lamp Hot"));
            Assert.IsFalse(Shown("World/Contact Lab/Board/Lamp Cold"));

            Rest(Torch);
            yield return Until(() => !Shown("World/Contact Lab/Board/Lamp Fire"), 2f);
            Assert.IsFalse(Shown("World/Contact Lab/Board/Lamp Fire"), "taken away, the lamp goes out");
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
            UdonBehaviour fire = Check("World/Contact Lab/Emitters/Campfire/Hearth");
            yield return Seconds(0.5f);
            Assert.AreEqual(SkillClock.Complete, State(fire), "the campfire starts lit");
            Assert.IsTrue(Shown("World/Contact Lab/Emitters/Campfire/Emitter"), "and emits");

            Touch(Lolly, fire);
            yield return Until(() => State(fire) == SkillClock.Idle, 6f);
            Assert.AreEqual(SkillClock.Idle, State(fire), "ice puts it out");
            Assert.IsFalse(Shown("World/Contact Lab/Emitters/Campfire/Emitter"), "and an unlit fire emits nothing");

            Rest(Lolly);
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
            const string course = "World/Contact Lab/Shape Course/";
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

            const string kiosk = "World/Contact Lab/Kiosk/";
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

        private const string Torch = "World/Camp/Torch", Spare = "World/Dungeon/Store Stand/Spare Torch", Flame = "Flame/Heat";
        private const string Lolly = "World/Ice Cart/Ice Lolly", Can = "World/Garden/Watering Can", Fan = "World/Garden/Paper Fan";
        private const string Wrench = "World/Workshop/Wrench", Mallet = "World/Workshop/Mallet";

        /// <summary>Holds a torch's wick in the campfire until it burns: the torches start unlit.</summary>
        private static IEnumerator LightTorch(string torch)
        {
            UdonBehaviour wick = Check(torch + "/Wick");
            Touch(torch, GameObject.Find("World/Camp/Heat").transform.position, "Wick");
            yield return Until(() => State(wick) == SkillClock.Complete, 4f);
            Assert.AreEqual(SkillClock.Complete, State(wick), "the campfire lights " + torch);
            yield return Until(() => Shown(torch + "/" + Flame), 1f);
        }

        [UnityTest]
        public IEnumerator AnUnlitTorchBurnsNothingAndWaterPutsALitOneOut()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return AnUnlitTorchBurnsNothingAndWaterPutsALitOneOutPlayed();
        }

        private static IEnumerator AnUnlitTorchBurnsNothingAndWaterPutsALitOneOutPlayed()
        {
            UdonBehaviour planks = Check("World/Dungeon/Planks");
            UdonBehaviour wick = Check(Torch + "/Wick");
            Assert.IsFalse(Shown(Torch + "/Flame"), "the torch in its stand is unlit");
            Touch(Torch, planks, Flame);
            yield return Seconds(1f);
            Assert.AreEqual(0f, Progress(planks), 0.0001f, "an unlit torch burns nothing");
            Rest(Torch);

            yield return LightTorch(Torch);
            Rest(Torch);
            yield return Seconds(1f);
            Assert.AreEqual(SkillClock.Complete, State(wick), "out of the fire it keeps burning");

            Touch(Can, wick);
            yield return Until(() => !Shown(Torch + "/Flame"), 4f);
            Assert.IsFalse(Shown(Torch + "/Flame"), "water puts it out");
            Rest(Can);
            yield return Seconds(1f);
            Assert.AreNotEqual(SkillClock.Complete, State(wick), "and it stays out");
        }

        [UnityTest]
        public IEnumerator TheDungeonHearsTraitsFromTheWorldAlone()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();
            yield return TheDungeonHearsTraitsFromTheWorldAlonePlayed();
        }

        private static IEnumerator TheDungeonHearsTraitsFromTheWorldAlonePlayed()
        {
            // An avatar's tester carries the same traits as the tools. The dungeon's receivers that
            // carry a trait take world contacts only; the ones that take avatars carry only the
            // master key's tag and the torsos the ring counts.
            int worldOnly = 0;
            foreach (VRCContactReceiver receiver in GameObject.Find("World/Dungeon").GetComponentsInChildren<VRCContactReceiver>(true))
            {
                bool traits = receiver.collisionTags.Any(tag => WorldBuild.Traits.Contains(tag) || tag == SkillTags.Technician);
                if (traits)
                {
                    Assert.AreEqual(DynamicsUsageFlags.World, receiver.contentTypes, receiver.name + " hears traits from the world alone");
                    worldOnly++;
                }
                else
                {
                    CollectionAssert.IsSubsetOf(receiver.collisionTags, new[] { SkillTags.GameMaster, SkillTags.Torso }, receiver.name + " hears avatars only for the key and torsos");
                }
            }
            Assert.Greater(worldOnly, 10, "every puzzle has a receiver for the world's tools");
            yield break;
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
            const string kiosk = "World/Contact Lab/Kiosk/";
            Networking.LocalPlayer.TeleportTo(new Vector3(14f, 0.1f, -1f), Quaternion.identity);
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
            GameObject wrench = GameObject.Find(Wrench);
            Vector3 home = wrench.transform.position;
            UdonBehaviour tether = wrench.GetComponents<UdonBehaviour>().First(udon => udon.TryGetProgramVariable("wait", out object _));
            // Two minutes is a long test: the same rule at one second.
            tether.SetProgramVariable("wait", 1f);
            wrench.transform.position = home + new Vector3(0f, 0f, -6f);
            yield return Until(() => Vector3.Distance(wrench.transform.position, home) < 0.1f, 5f);
            Assert.Less(Vector3.Distance(wrench.transform.position, home), 0.1f, "left lying away from the workshop, it goes back");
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
