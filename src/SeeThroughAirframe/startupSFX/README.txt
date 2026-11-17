Startup SFX folder

Place a custom startup sound here and enable "Startup SFX Enabled" in
F10 > Startup.

Supported formats:
  .ogg   OGG Vorbis
  .wav   WAV
  .mp3   MP3

Rules:
  - Use a filename only, or a relative path inside this folder.
  - Absolute paths are rejected.
  - ".." path traversal is rejected.
  - If the configured path is empty or missing, the mod prefers a file
    named startup.* and otherwise uses the first supported file.

Volume:
  The Startup SFX Trim slider is multiplied by the game's Interface
  mixer volume.

Fade:
  FadeWithAnimation fades the sound out with the startup reveal.
  LetClipFinish lets the clip play to the end.

Reload:
  The Reload Startup SFX button is available in the F11 Debug Center.

No audio files are shipped with the mod. Supply your own licensed audio.
