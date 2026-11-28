using System;
namespace CityForge.Props
{
    public enum TrafficSignalAspect { Off, Red, Amber, Green }
    // Preview timing only. A real junction controller must own right-of-way.
    public static class TrafficSignalTiming
    {
        public static TrafficSignalAspect AspectAt(double elapsed, double greenSeconds, double amberSeconds, double redSeconds)
        {
            if (double.IsNaN(elapsed) || double.IsInfinity(elapsed)) throw new ArgumentOutOfRangeException(nameof(elapsed));
            Validate(greenSeconds, nameof(greenSeconds)); Validate(amberSeconds, nameof(amberSeconds)); Validate(redSeconds, nameof(redSeconds));
            double period = greenSeconds + amberSeconds + redSeconds;
            if (double.IsInfinity(period)) throw new ArgumentOutOfRangeException(nameof(greenSeconds));
            double phase = elapsed % period; if (phase < 0) phase += period;
            return phase < greenSeconds ? TrafficSignalAspect.Green : phase < greenSeconds + amberSeconds ? TrafficSignalAspect.Amber : TrafficSignalAspect.Red;
        }
        static void Validate(double duration, string name)
        {
            if (duration <= 0 || double.IsNaN(duration) || double.IsInfinity(duration)) throw new ArgumentOutOfRangeException(name);
        }
    }
}
