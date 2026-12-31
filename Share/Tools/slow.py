"""Makes a recording slower or faster without changing its pitch. Run by mix.sh inside Blender, which brings the Rubber Band stretcher.
blender -b --factory-startup -P slow.py -- <in.wav> <out.wav> <speed>      speed: .9 is 10% slower"""
import sys, aud
a, b, speed = sys.argv[sys.argv.index('--') + 1:]
s = aud.Sound.file(a).timeStretchPitchScale(1 / float(speed), 1.0, aud.STRETCHER_QUALITY_HIGH, False)
s.write(b, 48000, aud.CHANNELS_STEREO, aud.FORMAT_S24, aud.CONTAINER_WAV, aud.CODEC_PCM, 0)
