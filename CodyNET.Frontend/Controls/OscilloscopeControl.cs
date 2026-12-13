using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace CodyNET.Frontend.Controls;

public class OscilloscopeControl : Control
{
    public short[]? Samples { get; set; }

    public override void Render(DrawingContext context)
    {
        double width = Bounds.Width;
        double height = Bounds.Height;
        double middle = height / 2;

        context.FillRectangle(Brushes.Black, new Rect(Bounds.Size));
        if (Samples == null)
            return;

        var pen = new Pen(Brushes.LimeGreen, 1);
        // draws lines from sample to sample plotting the wave
        for (int i = 1; i < Samples.Length; i++)
        {
            // x: sample index y: sample value (-32768..32767) over height
            var from = new Point((i - 1) * width / (Samples.Length - 1), middle - Samples[i - 1] / 32768.0 * 1.5 * middle);
            var to = new Point(i * width / (Samples.Length - 1), middle - Samples[i] / 32768.0 * 1.5 * middle);
            context.DrawLine(pen, from, to);
        }
    }
}