using System;
using AwA.Arc.Gallery;
using AwAUI.Desktop;

#if ARC_GALLERY_MEDIA
AwA.Arc.Audio.ArcAudio.UseNativeBackend();
AwA.Arc.Video.ArcVideo.UseNativeBackend();
#endif

bool dark = Array.IndexOf(args, "--dark") >= 0;
string? page = Option("--page");

return AwAppBuilder.Create()
    .UseDevToolsPanel()
    .RunApplication(new ArcGalleryApp(page, dark), args);

string? Option(string name)
{
    int i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}
