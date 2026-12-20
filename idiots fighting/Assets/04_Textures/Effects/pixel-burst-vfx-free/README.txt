Pixel Burst VFX · FREE v1.1
===========================

6 animated pixel art effects for any 2D game: explosion, hit spark, slash, fireball, heal and pickup sparkle.
Free for commercial use. Every pixel is drawn by our own code. No generative AI was used.

The FULL pack has all 18 effects in 10 colour palettes (180 animations), 4x sheets and the palettes:
https://dotplays.itch.io/pixel-burst-vfx

EFFECTS
  explosion         48x48   12 frames  one-shot impact
  hit_spark         32x32    6 frames  one-shot impact
  slash             48x48    8 frames  one-shot impact
  fireball          32x32    6 frames  loop     elemental
  heal_loop         48x48   12 frames  loop     buff
  pickup_sparkle    32x32    8 frames  one-shot misc

FILES
  sheets/1x/          horizontal sprite sheets, one row, frames left to right (transparent PNG)
  sheets/2x/    the same sheets scaled with nearest neighbour
  frames/             every frame as its own PNG (1x)
  gif_previews/       4x previews on a dark background
  godot/              Godot 4 SpriteFrames (.tres) that point at sheets/1x
  effects.json        frame size, frame count, fps, loop and sheet path for every effect
  palettes/           the colour palettes as .hex (Aseprite / Lospec) and .gpl (GIMP, Krita)

All frames are square, the effect is centred, pivot = centre. Suggested speed 12 fps.

GODOT 4 (ready to use, v1.1)
  1. Copy the whole pack folder anywhere under res:// (keep its folders together).
  2. Open godot/demo/demo.tscn and press F6 to see every effect. Left/Right changes colours, click spawns.
  3. Use an effect either way:
     - Drag a scene from godot/scenes/ into your level. It plays on its own; one-shot effects free themselves
       when they end, looping ones keep playing. Change "Palette" in the Inspector to recolour it.
     - Or spawn it from code in one line (class PixelBurstVFX, file godot/pixel_burst_vfx.gd):
         PixelBurstVFX.spawn(self, "explosion", global_position)
         PixelBurstVFX.spawn(self, "explosion", global_position, "", rotation, true)  # colours, angle, flip
       PixelBurstVFX.ids() lists every effect, PixelBurstVFX.palettes(id) its colours.
  Pivots are already set (muzzle flashes start at the barrel, status effects sit on the feet, ...).
  Pixels stay sharp without changing project settings (each node uses Nearest filtering).
  godot/<palette>/*.tres are the plain SpriteFrames if you prefer to build your own nodes.
  If you own both the FREE and FULL pack, keep only one of them in the project (same class name).

UNITY
  Import a sheet, Texture Type Sprite (2D and UI), Sprite Mode Multiple, Filter Point, Compression None.
  Sprite Editor > Slice > Grid By Cell Size (frame size from the table above), then drag the slices into the scene
  to make an animation clip.

PHASER / OTHERS
  this.load.spritesheet('explosion', 'sheets/1x/explosion.png', { frameWidth: 48, frameHeight: 48 });
  Frame sizes are in effects.json, so you can load everything in a loop.

CHANGES
  v1.1  Godot 4 ready: drag-and-drop scenes, one-line spawn helper, demo gallery, palette swap in the Inspector.
