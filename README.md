## JingleSharp
![JingleSharp Main Banner](docs/images/banner.webp)

A C# console application that performs "Jingle Bells" as a two-handed piano arrangement and displays the lyrics alongside the music.

## Features

- Plays the melody (right hand) and chord accompaniment (left hand) simultaneously
- Displays the lyrics on a single, continuously updated console line
- Shows a Christmas greeting when the performance ends

## Requirements

- Windows with a MIDI output device (the built-in Microsoft synthesizer is sufficient)
- .NET Framework 4.7.2 or later
- NAudio 2.1.0

## Getting Started

### Run the release build

1. Download the latest archive from the [Releases](https://github.com/dulanjayabhanu/JingleSharp/releases) page.
2. Extract all files into one folder.
3. Run `JingleSharp.exe`.

### Build from source

1. Clone the repository: `git clone https://github.com/dulanjayabhanu/JingleSharp.git`
2. Open the solution in JetBrains Rider or Visual Studio.
3. Restore the NuGet packages.
4. Build and run the project.

## Design Highlights

| Challenge | Approach |
|---|---|
| Playing both hands and showing lyrics at once | Three asynchronous tasks, coordinated with `Task.WhenAll` |
| Timing drift from repeated `Task.Delay` calls | A shared `Stopwatch`; each task waits until an absolute target time, so delays do not accumulate |
| Concurrent access to the MIDI device | A `lock` around every message sent |
| Notes shared between both hands | Separate MIDI channels, so releasing a note in one hand does not cut off the other |
| Natural articulation | Melody notes are held for 90% of their duration and chords for 95% |
| Balance between melody and accompaniment | Chords are played at 75% of the melody volume |
| Repeated chords | Each chord is defined once and reused in a progression array |

## How It Works

The song is stored as arrays of tuples that pair notes, chords, or lyric lines with their durations in milliseconds. NAudio sends MIDI "note on" and "note off" messages to the Windows synthesizer, which produces the sound. The `MidiOut` device is wrapped in a `using` block so that it is released when the program finishes.

## Built With

- C#
- [NAudio](https://github.com/naudio/NAudio)

## License

This project is licensed under the [MIT License](LICENSE).