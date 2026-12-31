using System;

namespace AwA.Arc.Special.Ai;

internal sealed partial class TrainingRunPlayer
{
    internal const int TriageTotal = 1860;
    private const double QueueDuration = 1.3;
    private const double LoadingDuration = .9;
    private const double RunDuration = 14;

    private bool AdvanceTriage(double seconds)
    {
        if (!_started)
        {
            _phaseTime += seconds;
            if (_phaseTime < QueueDuration) return false;
            if (Status == TrainingRunStatus.Queued)
            {
                Status = TrainingRunStatus.Running;
                Activity = "Loading weights · 48,210 examples";
            }
            if (_phaseTime < QueueDuration + LoadingDuration) return true;
            seconds = _phaseTime - QueueDuration - LoadingDuration;
            _started = true;
            Activity = null;
            AddEvent(TrainingRunEventKind.Start, "Training started on " + _hardware, 0);
            SampleTriage(0);
        }

        _stepPosition = Math.Min(TriageTotal, _stepPosition + seconds * TriageTotal / RunDuration);
        bool fail = Scenario == TrainingRunScenario.Oom && !_oomDone && _stepPosition >= OomStep;
        if (fail) _stepPosition = OomStep;
        int next = (int)Math.Floor(_stepPosition + 1e-7);
        for (int i = (Step / SampleEvery + 1) * SampleEvery; i <= next; i += SampleEvery)
        {
            SampleTriage(i);
            switch (i)
            {
                case 310 or 930 or 1550:
                    AddEvent(TrainingRunEventKind.Eval,
                        i == 310 ? "Eval: 0.71 accuracy" : i == 930 ? "Eval: 0.82 accuracy" : "Eval: 0.86 accuracy", i);
                    break;
                case 620 or 1240:
                    _lastCheckpoint = i;
                    AddEvent(TrainingRunEventKind.Checkpoint, i == 620 ? "Checkpoint saved · epoch 1" : "Checkpoint saved · epoch 2", i);
                    break;
            }
        }
        Step = next;
        UpdateTriageClock();
        if (fail)
        {
            _oomDone = true;
            Status = TrainingRunStatus.Failed;
            ErrorText = "CUDA out of memory on GPU 3 at step 940";
            Eta = null;
            AddEvent(TrainingRunEventKind.Error, "Out of memory · GPU 3", Step);
        }
        else if (Step == TriageTotal)
        {
            Status = TrainingRunStatus.Completed;
            Eta = null;
            AddEvent(TrainingRunEventKind.Done, "Training complete · 0.86 accuracy", Step);
        }
        return true;
    }

    private void UpdateTriageClock()
    {
        // Sixty warm-up steps, followed by a cosine schedule.
        LearningRate = Step < 60 ? 2e-4 * Step / 60.0
            : 2e-5 + 9e-5 * (1 + Math.Cos(Math.PI * (Step - 60) / (TriageTotal - 60)));
        double elapsed = Math.Round(Step * QueuedEtaSeconds / TriageTotal);
        Elapsed = TimeSpan.FromSeconds(elapsed);
        Eta = TimeSpan.FromSeconds(QueuedEtaSeconds - elapsed);
    }

    private void SampleTriage(int step)
    {
        int i = step / SampleEvery;
        double? validation = step % 60 == 0 ? ValidationCurve[step / 60] * .001 : null;
        _loss.Add(new TrainingRunLossPoint(step, TrainCurve[i] * .001, validation));
        LossVersion++;
    }

    // Values displayed by the demo at each ten-step sample and sixty-step validation.
    private static ReadOnlySpan<ushort> TrainCurve =>
    [
        2035, 2011, 1994, 1952, 1915, 1875, 1821, 1769, 1706, 1650, 1606, 1569,
        1517, 1463, 1419, 1377, 1340, 1309, 1265, 1221, 1194, 1155, 1134, 1099,
        1081, 1047, 1014, 990, 969, 949, 927, 906, 877, 853, 840, 823,
        801, 792, 776, 754, 742, 724, 702, 693, 680, 671, 656, 637,
        631, 618, 607, 605, 590, 578, 574, 568, 566, 559, 550, 538,
        537, 526, 516, 506, 483, 479, 463, 463, 461, 445, 447, 439,
        430, 432, 428, 429, 428, 412, 411, 398, 403, 397, 386, 382,
        384, 386, 383, 380, 374, 366, 368, 367, 366, 357, 356, 351,
        356, 360, 362, 363, 355, 345, 339, 339, 342, 342, 340, 337,
        335, 328, 335, 335, 336, 338, 341, 343, 331, 331, 328, 326,
        326, 323, 320, 319, 306, 303, 293, 286, 289, 290, 289, 285,
        282, 283, 282, 281, 283, 282, 282, 285, 280, 272, 270, 276,
        275, 273, 278, 275, 270, 267, 273, 274, 267, 265, 269, 265,
        269, 264, 262, 265, 270, 271, 264, 266, 265, 259, 260, 263,
        266, 267, 269, 269, 264, 269, 269, 261, 262, 256, 254, 258,
        264, 267, 268, 267, 267, 268, 262,
    ];

    private static ReadOnlySpan<ushort> ValidationCurve =>
    [
        1920, 1653, 1429, 1249, 1107, 983, 892, 812, 746, 696, 652, 620,
        596, 571, 555, 535, 519, 510, 505, 494, 489, 480, 482, 473,
        476, 478, 472, 472, 472, 469, 478, 474,
    ];
}
