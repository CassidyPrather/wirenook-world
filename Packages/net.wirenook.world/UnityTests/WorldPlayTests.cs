using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using VRC.SDK3.ClientSim;
using VRC.SDKBase;
using VRC.Udon;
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
    /// In an edit-mode test `yield return null` waits for the editor's next tick, not the game's
    /// next frame: about a hundred pass per frame. Wait on a condition, or on Time.frameCount with
    /// <see cref="Frames"/>, never on a number of yields.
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

        [UnityTest]
        public IEnumerator TheLocalPlayerSpawnsAtTheSpawnPoint()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();

            VRCPlayerApi player = Networking.LocalPlayer;
            Assert.IsTrue(player.isLocal);
            Assert.IsTrue(player.isMaster, "alone in the instance, the local player is its master");

            Vector3 spawn = GameObject.Find("World/Spawn").transform.position;
            Vector3 position = player.GetPosition();
            Assert.Less(Vector2.Distance(new Vector2(position.x, position.z), new Vector2(spawn.x, spawn.z)), 0.5f,
                $"player at {position}, spawn at {spawn}");
        }

        [UnityTest]
        public IEnumerator InteractingWithTheCubeTogglesTheLamp()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();

            GameObject cube = GameObject.Find("World/ToggleCube");
            GameObject lamp = cube.transform.Find("Lamp").gameObject;
            UdonBehaviour udon = cube.GetComponent<UdonBehaviour>();
            Assert.IsFalse(lamp.activeSelf, "the lamp starts hidden");
            Assert.AreEqual(false, udon.GetProgramVariable("shown"));

            // What ClientSim calls when the player aims at an object and presses Use. Aiming and
            // pressing are not simulated here; the helper is the one ClientSim put on the object.
            var interactable = cube.GetComponent<IClientSimInteractable>();
            Assert.IsNotNull(interactable, "ClientSim gives every object with an Udon Interact event a helper");
            Assert.IsTrue(interactable.CanInteract());
            Assert.AreEqual("Toggle", interactable.GetInteractText());

            interactable.Interact();
            yield return Frames(1);
            Assert.IsTrue(lamp.activeSelf, "interacting shows the lamp");
            Assert.AreEqual(true, udon.GetProgramVariable("shown"), "and sets the synced field");
            Assert.IsTrue(Networking.IsOwner(Networking.LocalPlayer, cube));

            interactable.Interact();
            yield return Frames(1);
            Assert.IsFalse(lamp.activeSelf, "interacting again hides it");
            Assert.AreEqual(false, udon.GetProgramVariable("shown"));
        }

        [UnityTest]
        public IEnumerator FireBroughtToTheBasinIsCounted()
        {
            OpenWorld();
            yield return new EnterPlayMode();
            yield return WaitForClientSim();

            GameObject basin = GameObject.Find("World/FireBasin");
            GameObject ember = GameObject.Find("World/Ember");
            UdonBehaviour udon = basin.GetComponent<UdonBehaviour>();
            Assert.AreEqual(0, udon.GetProgramVariable("count"));
            Assert.AreEqual(0f, udon.GetProgramVariable("progress"));

            Vector3 away = ember.transform.position;

            // Bring the ember in: the world's own contact sender meets the world's receiver.
            ember.transform.position = basin.transform.position;
            yield return WaitFor(udon, "count", 1);
            Assert.AreEqual(1, udon.GetProgramVariable("count"), "one contact entering is one count");
            Assert.AreEqual(1, udon.GetProgramVariable("touching"));
            Assert.AreEqual(1f / 3f, (float)udon.GetProgramVariable("progress"), 0.0001f);

            // Resting inside is not entering again.
            yield return Frames(10);
            Assert.AreEqual(1, udon.GetProgramVariable("count"));

            // Taking it out raises OnContactExit.
            ember.transform.position = away;
            yield return WaitFor(udon, "touching", 0);
            Assert.AreEqual(0, udon.GetProgramVariable("touching"), "the contact left");
            Assert.AreEqual(1, udon.GetProgramVariable("count"));

            // And bringing it back counts again.
            ember.transform.position = basin.transform.position;
            yield return WaitFor(udon, "count", 2);
            Assert.AreEqual(2, udon.GetProgramVariable("count"));

            Transform gauge = basin.transform.Find("Gauge");
            Assert.AreEqual(2f / 3f, gauge.localScale.y, 0.0001f, "the gauge follows the progress");
        }

        private static IEnumerator WaitForClientSim()
        {
            float deadline = Time.realtimeSinceStartup + ReadyTimeout;
            while (!(ClientSimMain.HasInstance() && Utilities.IsValid(Networking.LocalPlayer) && Networking.IsNetworkSettled))
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "ClientSim did not become ready");
                yield return null;
            }

            // ClientSim releases Udon once it is ready; Start runs on the frame after.
            yield return Frames(3);
        }

        /// <summary>Waits, for a few seconds at most, until an int variable of the program has that value.</summary>
        private static IEnumerator WaitFor(UdonBehaviour udon, string variable, int value)
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while ((int)udon.GetProgramVariable(variable) != value && Time.realtimeSinceStartup < deadline)
                yield return null;
        }

        /// <summary>Waits for that many frames of the game, however many editor ticks that takes.</summary>
        private static IEnumerator Frames(int count)
        {
            int until = Time.frameCount + count;
            while (Time.frameCount < until) yield return null;
        }
    }
}
