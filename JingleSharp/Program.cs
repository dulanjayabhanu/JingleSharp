using System;
using System.Diagnostics;
using System.Threading.Tasks;
using NAudio.Midi;

namespace JingleSharp
{
    internal static class Program
    {
        // ensures that only one task sends a MIDI message at a time
        private static readonly object MidiLock = new object();
        
        public static async Task Main(string[] args)
        {
            // channels
            const int channel1 = 1;
            const int channel2 = 2;
            
            // volumes
            const int maxVolume = 127;
            const int minVolume = 0;

            // notes
            const int g3 = 55; // G3 (below middle C)
            const int a3 = 57; // A3
            const int b3 = 59; // Low B
            const int c4  = 60; // C4 (middle C)
            const int d4  = 62; // D4
            const int e4  = 64; // E4
            const int f4  = 65; // F4
            const int g4  = 67; // G4
            const int a4  = 69; // A4

            // press duration
            const int eighthPress      = 150;  // 0.5 beat
            const int shortPress       = 300;  // 1 beat
            const int dottedShortPress = 450;  // 1.5 beats
            const int longPress        = 600;  // 2 beats
            const int dottedLongPress  = 900;  // 3 beats
            const int extraLongPress   = 1200; // 4 beats

            (int, int)[] notes = 
            {
                // verse
                (g3, shortPress), (e4, shortPress), (d4, shortPress), (c4, shortPress),
                (g3, dottedLongPress), (g3, eighthPress), (g3, eighthPress),

                (g3, shortPress), (e4, shortPress), (d4, shortPress), (c4, shortPress),
                (a3, extraLongPress),
            
                (a3, shortPress), (f4, shortPress), (e4, shortPress), (d4, shortPress),
                (b3, extraLongPress),

                (g4, shortPress), (g4, shortPress), (f4, shortPress), (d4, shortPress),
                (e4, extraLongPress),
            
                (g3, shortPress), (e4, shortPress), (d4, shortPress), (c4, shortPress),
                (g3, extraLongPress),
                
                (g3, shortPress), (e4, shortPress), (d4, shortPress), (c4, shortPress),
                (a3, dottedLongPress), (a3, shortPress),
            
                (a3, shortPress), (f4, shortPress), (e4, shortPress), (d4, shortPress),
                (g4, shortPress), (g4, shortPress), (g4, shortPress), (g4, shortPress),
            
                (a4, shortPress), (g4, shortPress), (f4, shortPress), (d4, shortPress),
                (c4, extraLongPress),
            
                // chorus
                (e4, shortPress), (e4, shortPress), (e4, longPress),
                (e4, shortPress), (e4, shortPress), (e4, longPress),
            
                (e4, shortPress), (g4, shortPress), (c4, dottedShortPress), (d4, eighthPress),
                (e4, extraLongPress),
            
                (f4, shortPress), (f4, shortPress), (f4, dottedShortPress), (f4, eighthPress),
                (f4, shortPress), (e4, shortPress), (e4, shortPress), (e4, eighthPress), (e4, eighthPress),
            
                (e4, shortPress), (d4, shortPress), (d4, shortPress), (e4, shortPress),
                (d4, longPress), (g4, longPress),
            
                (e4, shortPress), (e4, shortPress), (e4, longPress),
                (e4, shortPress), (e4, shortPress), (e4, longPress),

                (e4, shortPress), (g4, shortPress), (c4, dottedShortPress), (d4, eighthPress),
                (e4, extraLongPress),
            
                (f4, shortPress), (f4, shortPress), (f4, dottedShortPress), (f4, eighthPress),
                (f4, shortPress), (e4, shortPress), (e4, shortPress), (e4, eighthPress), (e4, eighthPress),
            
                (g4, shortPress), (g4, shortPress), (f4, shortPress), (d4, shortPress),
                (c4, extraLongPress),
                
            };

            int[] c  = { 48, 52, 55 };   // C major
            int[] f  = { 48, 53, 57 };   // F major
            int[] g  = { 47, 50, 55 };   // G major
            int[] g7 = { 47, 50, 53 };   // G7
            int[] d7 = { 48, 50, 54 };   // D7
            
            int[][] progression =
            {
                // verse
                c, c, c, f,
                f, g, g7, c,
                c, c, c, f,
                f, g, g7, c,

                // chorus
                c, c, c, c,
                f, c, d7, g,
                c, c, c, c,
                f, c, g7, c
            };
            
            (int[], int)[] chords = Array.ConvertAll(
                progression, 
                chord => (chord, extraLongPress)
                );
            
            (string, int)[] lyrics =
            {
                // verse
                ("Dashing through the snow", 2100),
                ("In a one-horse open sleigh", 2700),
                ("O'er the fields we go", 2400),
                ("Laughing all the way", 2400),
                ("Bells on bobtail ring", 2400),
                ("Making spirits bright", 2400),
                ("What fun it is to ride and sing", 2400),
                ("A sleighing song tonight", 2400),

                // chorus
                ("Jingle bells, jingle bells", 2400),
                ("Jingle all the way", 2400),
                ("Oh what fun it is to ride", 2400),
                ("In a one-horse open sleigh, hey!", 2400),
                ("Jingle bells, jingle bells", 2400),
                ("Jingle all the way", 2400),
                ("Oh what fun it is to ride", 2400),
                ("In a one-horse open sleigh", 2400)
            };
            
            using (MidiOut midiOut = new MidiOut(0))
            {
                Stopwatch stopwatch = Stopwatch.StartNew();

                Console.Clear();
                Console.WriteLine("Jingle Bells song playing...");
                
                // play both hands and display the lyrics concurrently, then wait for all to finish
                await Task.WhenAll(
                    PlayRightHand(channel1, midiOut, notes, stopwatch, maxVolume, minVolume),
                    PlayLeftHand(channel2, midiOut, chords, stopwatch, maxVolume, minVolume),
                    DisplayLyrics(lyrics, stopwatch)
                    );

                Console.Clear();
                Console.WriteLine("Merry Christmas!!");
                Console.ReadKey();
            }
        }

        private static Task WaitUntil(Stopwatch stopwatch, int targetMs)
        {
            /* all tasks share the same Stopwatch. Subtracting the elapsed time from the target time gives the
             remaining wait, so small delays do not accumulate */
            return Task.Delay(
                Math.Max(0, targetMs - Convert.ToInt32(stopwatch.ElapsedMilliseconds)) 
                );
        }

        private static async Task DisplayLyrics(
            (string, int)[] lyrics, 
            Stopwatch stopwatch
            )
        {
            int start = 0;
            foreach ((string line, int duration) in lyrics)
            {
                Console.Write("\r" + line.PadRight(40));
                start += duration;
                await WaitUntil(stopwatch, start);
            }
            
            Console.WriteLine();
        }

        private static async Task PlayRightHand(
            int channel, 
            MidiOut midiOut, (int, int)[] notes, 
            Stopwatch stopwatch, 
            int maxVolume, 
            int minVolume
            )
        {
            int start = 0;
            foreach ((int note, int pressTime) in notes)
            {
                lock (MidiLock)
                {
                    midiOut.Send(MidiMessage.StartNote(note, maxVolume, channel).RawData);
                }

                // hold the key for 90% of the note's duration
                int holdTime = Convert.ToInt32(pressTime * 0.9);
                await WaitUntil(stopwatch, start + holdTime);

                lock (MidiLock)
                {
                    midiOut.Send(MidiMessage.StopNote(note, minVolume, channel).RawData);
                }

                // leave the remaining 10% as a short gap before the next note
                start += pressTime;
                await WaitUntil(stopwatch, start);
            }
        }

        private static async Task PlayLeftHand(
            int channel, 
            MidiOut midiOut, (int[], int)[] chords, 
            Stopwatch stopwatch, 
            int maxVolume, 
            int minVolume
            )
        {
            // play the left hand slightly softer (75% of the maximum volume)
            int chordVolume = Convert.ToInt32(maxVolume * 0.75);
            
            int start = 0;
            foreach ((int[] chordNotes, int pressTime) in chords)
            {
                lock (MidiLock)
                {
                    foreach (int note in chordNotes)
                    {
                        midiOut.Send(MidiMessage.StartNote(note, chordVolume, channel).RawData);
                    }
                }

                // hold the chord for 95% of its duration
                int holdTime = Convert.ToInt32(pressTime * 0.95);
                await WaitUntil(stopwatch, start + holdTime);

                lock (MidiLock)
                {
                    foreach (int note in chordNotes)
                    {
                        midiOut.Send(MidiMessage.StopNote(note, minVolume, channel).RawData);
                    }
                }

                // leave the remaining 5% as a short gap before the next chord.
                start += pressTime;
                await WaitUntil(stopwatch, start);
            }
        }
    }
}