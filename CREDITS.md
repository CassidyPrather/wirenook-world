# Credits

Contents, unless otherwise specified, AGPLv3: [LICENSE](LICENSE).
VRChat/Unity linking exception: [LICENSE_ADDENDUM](LICENSE_ADDENDUM).

| Asset | Source | Author | License |
| --- | --- | --- | --- |
| `Packages/net.wirenook.world/Spec/wirenook-palette.png`, `.json`, `.toml` | The wirenook.net palette, copied from <https://github.com/CassidyPrather/wirenook-assets> (`Packages/net.wirenook.assets/Textures/`) | Cassidy Prather | AGPL-3.0-or-later |
| `Packages/com.vrchat.core.bootstrap/` | VRChat package bootstrapper, vendored unmodified from <https://github.com/vrchat-community/template-package> | VRChat | [VRCHAT DISTRO LICENSE FILE](Packages/com.vrchat.core.bootstrap/License.md) |
| `Packages/red.sim.lightvolumes/` (VPM dependency, not in git; `scripts/world.sh setup` installs it) | VRC Light Volumes 3.0.1: the baked volumes that light moving things in the volume room and the darkroom, and the sample shader `Light Volume Samples/Light Volume PBR` on the beam, the post and the carry ball. <https://github.com/REDSIM/VRCLightVolumes> | REDSIM | MIT |
| `Packages/net.wirenook.world/Sounds/recorded/fire.ogg`, `torch-a.ogg`, `torch-b.ogg`, `torch-c.ogg` | Fireplace Sound Loop, <https://opengameart.org/content/fireplace-sound-loop>. Made mono and 15 dB louder; the campfire is all of it and each torch a stretch of it with the low end taken off; each has its end faded into its start so that it loops without a seam (`scripts/make-recorded-sounds.py`) | PagDev | CC0 1.0 |
| `Packages/net.wirenook.world/Sounds/recorded/dungeon-air.ogg` | Loopable Dungeon Ambience, <https://opengameart.org/content/loopable-dungeon-ambience>. Made mono, its last two seconds faded into its first | JaggedStone | CC0 1.0 |
| `Packages/net.wirenook.world/Sounds/recorded/night-crickets.ogg`, `night-crickets-low.ogg`, `night-crickets-high.ogg` | Crickets Ambient Noise - loopable, <https://opengameart.org/content/crickets-ambient-noise-loopable> (`crickets_1.mp3`). Made mono and louder, the end faded into the start; the low and high ones are the same recording played 7% slower and 7% faster, which makes them other lengths as well as other pitches | Wolfgang_ | CC0 1.0 |
| `Packages/net.wirenook.world/Sounds/recorded/stone-door.ogg` | Stone Door, <https://opengameart.org/content/stone-door>. Made mono, 11 dB louder | bonebrah | CC0 1.0 |
| `Packages/net.wirenook.world/Meshes~/cloud_big.obj`, `cloud_small.obj` | KayKit Medieval Hexagon Pack 1.0 (`Assets/obj/decoration/nature/`), <https://kaylousberg.itch.io/kaykit-medieval-hexagon>, by way of the local CC0 mirror. Read face by face into the world's clouds (`WorldBuild.Sky.cs`), recoloured from the palette | Kay Lousberg | CC0 1.0 |
