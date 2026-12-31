using System.Threading.Tasks;
using AwAUI.Platform;

namespace AwA.Arc.Special.Tests.Fidelity;

internal sealed class AiTestClipboard : Clipboard
{
    public string? Text { get; private set; }
    public override ClipboardFormats SupportedFormats => ClipboardFormats.Text;
    public override Task<string?> GetTextAsync() => Task.FromResult(Text);

    public override Task<bool> SetTextAsync(string text)
    {
        Text = text;
        return Task.FromResult(true);
    }
}
