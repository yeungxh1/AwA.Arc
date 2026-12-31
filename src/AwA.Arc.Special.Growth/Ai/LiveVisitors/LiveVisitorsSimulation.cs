using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Special.Ai;

/// <summary>A city a <see cref="LiveVisitorsSimulation"/> sends people from.</summary>
public sealed class LiveVisitorsSimulationCity
{
    /// <summary>Creates an empty city; set its name, country and position.</summary>
    public LiveVisitorsSimulationCity()
    {
    }

    /// <summary>Creates a city with its name, ISO 3166 alpha-2 country code, position and weight.</summary>
    public LiveVisitorsSimulationCity(string name, string country, double latitude, double longitude, int weight = 1)
    {
        Name = name ?? string.Empty;
        Country = country ?? string.Empty;
        Latitude = latitude;
        Longitude = longitude;
        Weight = weight;
    }

    /// <summary>The city's name, shown in the ticker.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The ISO 3166 alpha-2 country code ("DE").</summary>
    public string Country { get; set; } = string.Empty;

    /// <summary>Latitude in degrees, north positive.</summary>
    public double Latitude { get; set; }

    /// <summary>Longitude in degrees, east positive.</summary>
    public double Longitude { get; set; }

    /// <summary>How much of the traffic comes from here, relative to the other cities.</summary>
    public int Weight { get; set; } = 1;
}

/// <summary>A page of the simulated site, with how much of the traffic it gets.</summary>
public sealed class LiveVisitorsSimulationPage
{
    /// <summary>Creates an empty page; set its path and weight.</summary>
    public LiveVisitorsSimulationPage()
    {
    }

    /// <summary>Creates a page with its path and weight.</summary>
    public LiveVisitorsSimulationPage(string path, int weight = 1)
    {
        Path = path ?? string.Empty;
        Weight = weight;
    }

    /// <summary>The page's path ("/pricing").</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>How many of the people on the site are here, relative to the other pages.</summary>
    public int Weight { get; set; } = 1;
}

/// <summary>A kind of conversion the simulated site records, with how often it happens.</summary>
public sealed class LiveVisitorsSimulationConversion
{
    /// <summary>Creates an empty conversion; set its label and weight.</summary>
    public LiveVisitorsSimulationConversion()
    {
    }

    /// <summary>Creates a conversion with its label and weight.</summary>
    public LiveVisitorsSimulationConversion(string label, int weight = 1)
    {
        Label = label ?? string.Empty;
        Weight = weight;
    }

    /// <summary>What happened, short and in the past tense ("Signed up").</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>How often it happens, relative to the other conversions.</summary>
    public int Weight { get; set; } = 1;
}

/// <summary>
/// A simulated visitors stream for a <see cref="LiveVisitors"/> card that has no <see cref="LiveVisitors.Count"/>
/// (1:1 port of official <c>TKCode.Arc.LiveVisitorsSimulation</c>): plays about <see cref="TypicalCount"/> people
/// spread over <see cref="SitePages"/>, a new arrival from one of <see cref="Cities"/> every 600ms, page counts that
/// drift every 1.2s, and one of <see cref="Conversions"/> every 2.4s. Has no timer of its own: call
/// <see cref="Advance"/> with the elapsed time. Deterministic from <see cref="Seed"/>.
/// </summary>
public sealed class LiveVisitorsSimulation
{
    /// <summary>Seconds between arrivals.</summary>
    public const double ArrivalInterval = 0.6;

    /// <summary>Seconds between conversions.</summary>
    public const double EventInterval = 2.4;

    /// <summary>Seconds an arrival stays on the map.</summary>
    public const double PingLifetime = 6;

    /// <summary>Seconds between drifts of the count and the page counts.</summary>
    public const double DriftInterval = 1.2;

    private const int EventLimit = 12;

    /// <summary>How far the count may wander below and above <see cref="TypicalCount"/>, as shares of it.</summary>
    private const double WanderDown = 20.0 / 128;

    private const double WanderUp = 24.0 / 128;

    private bool _analytics;
    private readonly Func<DateTimeOffset> _clock;
    private readonly List<(LiveVisitorsPing Ping, double Born)> _pings = [];
    private readonly List<LiveVisitorsEvent> _events = [];
    private Random _random = new(7);
    private IReadOnlyList<LiveVisitorsSimulationCity> _cities = [];
    private IReadOnlyList<LiveVisitorsSimulationPage> _sitePages = [];
    private IReadOnlyList<LiveVisitorsSimulationConversion> _conversions = [];
    private int _typicalCount;
    private int _seed;
    private int[] _pageCounts = [];
    private int _totalWeight;
    private double _time;
    private double _nextArrival;
    private double _nextEvent;
    private double _nextDrift;
    private int _serial;
    private int _target;

    /// <summary>Creates an empty stream with seed 7 on the system clock; set its data.</summary>
    public LiveVisitorsSimulation()
        : this(7)
    {
    }

    /// <summary>Creates the stream. The same <paramref name="seed"/> and data play the same traffic; <paramref name="clock"/> stamps the events.</summary>
    public LiveVisitorsSimulation(int seed, Func<DateTimeOffset>? clock = null)
    {
        _seed = seed;
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
        Restart();
    }

    /// <summary>
    /// Creates the default 21-city, 8-page, 3-conversion, ~128-visitor sample stream matching official TKCode.Arc demos and tests.
    /// </summary>
    public static LiveVisitorsSimulation CreateDefault(int seed = 7, Func<DateTimeOffset>? clock = null) =>
        new(seed, clock)
        {
            TypicalCount = 128,
            Cities =
            [
                new("San Francisco", "US", 37.77, -122.42, 5), new("New York", "US", 40.71, -74.01, 5), new("Austin", "US", 30.27, -97.74, 3),
                new("Toronto", "CA", 43.65, -79.38, 3), new("Mexico City", "MX", 19.43, -99.13, 2), new("São Paulo", "BR", -23.55, -46.63, 3),
                new("London", "GB", 51.51, -0.13, 5), new("Dublin", "IE", 53.35, -6.26, 2), new("Paris", "FR", 48.86, 2.35, 3),
                new("Amsterdam", "NL", 52.37, 4.90, 3), new("Berlin", "DE", 52.52, 13.40, 4), new("Zurich", "CH", 47.38, 8.54, 2),
                new("Stockholm", "SE", 59.33, 18.07, 2), new("Madrid", "ES", 40.42, -3.70, 2), new("Lagos", "NG", 6.52, 3.38, 2),
                new("Nairobi", "KE", -1.29, 36.82, 1), new("Bengaluru", "IN", 12.97, 77.59, 4), new("Singapore", "SG", 1.35, 103.82, 3),
                new("Seoul", "KR", 37.57, 126.98, 2), new("Tokyo", "JP", 35.68, 139.69, 4), new("Sydney", "AU", -33.87, 151.21, 3),
            ],
            SitePages =
            [
                new("/", 34), new("/pricing", 22), new("/docs/quickstart", 17), new("/blog/launch-week", 14),
                new("/changelog", 9), new("/signup", 8), new("/customers", 6), new("/docs/api/webhooks", 5),
            ],
            Conversions =
            [
                new("Signed up", 62),
                new("Upgraded to Pro", 28),
                new("Upgraded to Team", 10),
            ],
        };

    internal static LiveVisitorsSimulation CreateAnalytics(int seed, Func<DateTimeOffset> clock)
    {
        var sample = CreateDefault(seed, clock);
        sample._analytics = true;
        sample.Cities =
        [
            ..sample.Cities,
            new("Chicago", "US", 41.88, -87.63, 3), new("Seattle", "US", 47.61, -122.33, 3),
            new("Munich", "DE", 48.14, 11.58, 2), new("Osaka", "JP", 34.69, 135.50, 2),
        ];
        sample.SitePages =
        [
            new("/pricing", 31), new("/docs/quickstart", 26), new("/", 19), new("/changelog", 13),
            new("/blog/realtime-analytics", 10), new("/signup", 9), new("/customers", 9),
            new("/docs/api/webhooks", 8), new("/about", 3),
        ];
        return sample;
    }

    /// <summary>Raised after <see cref="Advance"/> changed the data.</summary>
    public event EventHandler? Changed;

    /// <summary>The cities people come from.</summary>
    public IReadOnlyList<LiveVisitorsSimulationCity> Cities
    {
        get => _cities;
        set
        {
            _cities = value ?? [];
            Restart();
        }
    }

    /// <summary>The pages of the site, with their share of the people on it.</summary>
    public IReadOnlyList<LiveVisitorsSimulationPage> SitePages
    {
        get => _sitePages;
        set
        {
            _sitePages = value ?? [];
            Restart();
        }
    }

    /// <summary>The conversions the ticker shows (signups, upgrades), with how often each happens.</summary>
    public IReadOnlyList<LiveVisitorsSimulationConversion> Conversions
    {
        get => _conversions;
        set
        {
            _conversions = value ?? [];
            Restart();
        }
    }

    /// <summary>About how many people are on the site: the count starts there and wanders within about 15% of it.</summary>
    public int TypicalCount
    {
        get => _typicalCount;
        set
        {
            _typicalCount = Math.Max(0, value);
            Restart();
        }
    }

    /// <summary>Seeds the traffic: the same seed and data play the same stream.</summary>
    public int Seed
    {
        get => _seed;
        set
        {
            _seed = value;
            Restart();
        }
    }

    /// <summary>The seconds the stream has played.</summary>
    public double Time => _time;

    /// <summary>People on the site right now.</summary>
    public int Count { get; private set; }

    /// <summary>The pages with people on them, busiest first.</summary>
    public IReadOnlyList<LiveVisitorsPage> Pages { get; private set; } = [];

    /// <summary>The arrivals of the last six seconds, newest first.</summary>
    public IReadOnlyList<LiveVisitorsPing> Visitors { get; private set; } = [];

    /// <summary>The recent conversions, newest first.</summary>
    public IReadOnlyList<LiveVisitorsEvent> Events { get; private set; } = [];

    /// <summary>Starts the stream over from its data: the count at <see cref="TypicalCount"/>, a few recent conversions and arrivals.</summary>
    public void Restart()
    {
        _random = new Random(_seed);
        _pings.Clear();
        _events.Clear();
        _time = 0;
        _serial = 0;
        _totalWeight = 0;
        for (int i = 0; i < _cities.Count; i++)
        {
            _totalWeight += Math.Max(0, _cities[i].Weight);
        }
        Count = _typicalCount;
        _target = _typicalCount;
        _pageCounts = new int[_sitePages.Count];
        SpreadPages();

        var now = _clock();
        if (_analytics)
        {
            _events.Add(new("berlin", "Signed up", "Berlin", "DE", now.AddSeconds(-4)) { Latitude = 52.52, Longitude = 13.40 });
            _events.Add(new("sf", "Upgraded to Pro", "San Francisco", "US", now.AddSeconds(-17)) { Latitude = 37.77, Longitude = -122.42 });
            _events.Add(new("tokyo", "Signed up", "Tokyo", "JP", now.AddSeconds(-39)) { Latitude = 35.68, Longitude = 139.69 });
            _events.Add(new("london", "Signed up", "London", "GB", now.AddSeconds(-78)) { Latitude = 51.51, Longitude = -0.13 });
        }
        ReadOnlySpan<int> ages = _analytics ? [] : [9, 34, 71, 138];
        for (int i = ages.Length - 1; i >= 0; i--)
        {
            if (PickCity() is { } city && PickConversion() is { } conversion)
            {
                _events.Insert(0, new LiveVisitorsEvent("e" + (++_serial).ToString(CultureInfo.InvariantCulture), conversion.Label, city.Name, city.Country, now.AddSeconds(-ages[i]))
                {
                    Latitude = city.Latitude,
                    Longitude = city.Longitude,
                });
            }
        }

        for (int i = 0; i < (_analytics ? 10 : 7); i++)
        {
            AddPing(LiveVisitorsPingKind.Visit, -i * ArrivalInterval * (_analytics ? 1 : 1.3));
        }

        _nextArrival = ArrivalInterval;
        _nextEvent = _analytics ? 1.5 : EventInterval;
        _nextDrift = DriftInterval;
        Publish();
    }

    /// <summary>Plays <paramref name="elapsed"/> of traffic. Returns whether anything changed (and then raises <see cref="Changed"/>).</summary>
    public bool Advance(TimeSpan elapsed)
    {
        double dt = Math.Max(0, elapsed.TotalSeconds);
        dt = Math.Min(dt, PingLifetime);
        if (dt <= 0)
        {
            return false;
        }
        double end = _time + dt;
        bool changed = false;
        while (true)
        {
            double next = Math.Min(_nextArrival, Math.Min(_nextEvent, _nextDrift));
            if (next > end)
            {
                break;
            }
            _time = next;
            if (next == _nextArrival)
            {
                changed |= AddPing(LiveVisitorsPingKind.Visit, _time);
                _nextArrival += ArrivalInterval;
            }
            else if (next == _nextEvent)
            {
                changed |= AddEvent();
                _nextEvent += EventInterval;
            }
            else
            {
                changed |= Drift();
                _nextDrift += DriftInterval;
            }
        }
        _time = end;
        int before = _pings.Count;
        for (int i = _pings.Count - 1; i >= 0; i--)
        {
            if (_time - _pings[i].Born > PingLifetime)
            {
                _pings.RemoveAt(i);
            }
        }
        changed |= _pings.Count != before;
        if (changed)
        {
            Publish();
            Changed?.Invoke(this, EventArgs.Empty);
        }
        return changed;
    }

    private LiveVisitorsSimulationCity? PickCity()
    {
        if (_totalWeight <= 0)
        {
            return null;
        }
        int pick = _random.Next(_totalWeight);
        for (int i = 0; i < _cities.Count; i++)
        {
            var city = _cities[i];
            int weight = Math.Max(0, city.Weight);
            if (pick < weight)
            {
                return city;
            }
            pick -= weight;
        }
        return null;
    }

    private LiveVisitorsSimulationConversion? PickConversion()
    {
        int total = 0;
        for (int i = 0; i < _conversions.Count; i++)
        {
            total += Math.Max(0, _conversions[i].Weight);
        }
        if (total <= 0)
        {
            return null;
        }
        double pick = _random.NextDouble() * total;
        for (int i = 0; i < _conversions.Count; i++)
        {
            var conversion = _conversions[i];
            int weight = Math.Max(0, conversion.Weight);
            if (pick < weight)
            {
                return conversion;
            }
            pick -= weight;
        }
        return null;
    }

    private bool AddPing(LiveVisitorsPingKind kind, double born)
    {
        if (PickCity() is not { } city)
        {
            return false;
        }
        double lat = city.Latitude + (_random.NextDouble() - 0.5) * (_analytics ? 2 : 5);
        double lon = city.Longitude + (_random.NextDouble() - 0.5) * (_analytics ? 3 : 7);
        var ping = new LiveVisitorsPing("v" + (++_serial).ToString(CultureInfo.InvariantCulture), lat, lon, kind)
        {
            City = city.Name,
        };
        _pings.Add((ping, born));
        return true;
    }

    private bool AddEvent()
    {
        if (PickCity() is not { } city || PickConversion() is not { } conversion)
        {
            return false;
        }
        string id = "e" + (++_serial).ToString(CultureInfo.InvariantCulture);
        _events.Insert(0, new LiveVisitorsEvent(id, conversion.Label, city.Name, city.Country, _clock())
        {
            Latitude = city.Latitude,
            Longitude = city.Longitude,
        });
        if (_events.Count > EventLimit)
        {
            _events.RemoveAt(_events.Count - 1);
        }
        var ping = new LiveVisitorsPing(id, city.Latitude, city.Longitude, LiveVisitorsPingKind.Event)
        {
            City = city.Name,
        };
        _pings.Add((ping, _time));
        return true;
    }

    private bool Drift()
    {
        if (_typicalCount <= 0)
        {
            return false;
        }
        if (_random.NextDouble() < 0.25)
        {
            int low = Math.Max(1, _typicalCount - (int)Math.Round(_typicalCount * WanderDown));
            int high = Math.Max(low, _typicalCount + (int)Math.Round(_typicalCount * WanderUp));
            _target = Math.Clamp(_target + _random.Next(-9, 10), low, high);
        }
        int step = Math.Sign(_target - Count) * _random.Next(1, 4);
        if (step == 0)
        {
            step = _random.Next(-1, 2);
        }
        Count = Math.Max(1, Count + step);
        if (_pageCounts.Length > 0)
        {
            int from = _random.Next(_pageCounts.Length);
            int to = _random.Next(_pageCounts.Length);
            int moved = Math.Min(_pageCounts[from], _random.Next(1, 6));
            _pageCounts[from] -= moved;
            _pageCounts[to] += moved;
            Rebalance();
        }
        return true;
    }

    private void SpreadPages()
    {
        int weights = 0;
        for (int i = 0; i < _sitePages.Count; i++)
        {
            weights += Math.Max(0, _sitePages[i].Weight);
        }
        if (weights <= 0)
        {
            return;
        }
        for (int i = 0; i < _sitePages.Count; i++)
        {
            _pageCounts[i] = (int)Math.Round(Count * (double)Math.Max(0, _sitePages[i].Weight) / weights);
        }
        Rebalance();
    }

    private void Rebalance()
    {
        int sum = 0;
        for (int i = 0; i < _pageCounts.Length; i++)
        {
            sum += _pageCounts[i];
        }
        int guard = 0;
        while (sum != Count && guard < 1000)
        {
            int index = _random.Next(_pageCounts.Length);
            if (sum < Count)
            {
                _pageCounts[index]++;
                sum++;
            }
            else if (_pageCounts[index] > 0)
            {
                _pageCounts[index]--;
                sum--;
            }
            guard++;
        }
    }

    private void Publish()
    {
        var pages = new List<LiveVisitorsPage>(_pageCounts.Length);
        for (int i = 0; i < _pageCounts.Length && i < _sitePages.Count; i++)
        {
            if (_pageCounts[i] > 0)
            {
                pages.Add(new LiveVisitorsPage(_sitePages[i].Path, _pageCounts[i]));
            }
        }
        pages.Sort(static (a, b) =>
            b.Visitors != a.Visitors ? b.Visitors.CompareTo(a.Visitors) : string.CompareOrdinal(a.Path, b.Path));
        Pages = pages;

        var pings = new List<LiveVisitorsPing>(_pings.Count);
        for (int i = _pings.Count - 1; i >= 0; i--)
        {
            pings.Add(_pings[i].Ping);
        }
        Visitors = pings;
        Events = [.. _events];
    }
}
