#import <AVFoundation/AVFoundation.h>

// Unity starts the iPhone audio session as "ambient", which the silent switch mutes. Video lessons need to be heard,
// so they ask for the playback category first (sound stays on with the switch set to silent, like any video app).
void Memotopia_PlaybackAudio(void)
{
    NSError* error = nil;
    [[AVAudioSession sharedInstance] setCategory:AVAudioSessionCategoryPlayback error:&error];
    [[AVAudioSession sharedInstance] setActive:YES error:&error];
    if (error != nil) NSLog(@"Memotopia_PlaybackAudio %@", error);
}
