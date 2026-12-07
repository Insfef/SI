using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public class ExperimentRunner : MonoBehaviour
{
    [System.Serializable]
    public class ExperimentCase
    {
        public string caseName = "Balanced";
        public float separationWeight = 1.5f;
        public float alignmentWeight = 1.0f;
        public float cohesionWeight = 1.0f;

        public ExperimentCase Copy()
        {
            return (ExperimentCase)MemberwiseClone();
        }
    }

    private struct Accumulator
    {
        public int samples;
        public float velocityAlignment;
        public float averagePairDistance;
        public float averageNearestDistance;
        public float averageNeighborCount;
        public float swarmSpread;

        public void Add(SwarmMetrics metrics)
        {
            samples++;
            velocityAlignment += metrics.VelocityAlignment;
            averagePairDistance += metrics.AveragePairDistance;
            averageNearestDistance += metrics.AverageNearestNeighborDistance;
            averageNeighborCount += metrics.AverageNeighborCount;
            swarmSpread += metrics.SwarmSpread;
        }
    }

    [Header("References")]
    [SerializeField] private BoidSettings settings;
    [SerializeField] private BoidManager boidManager;
    [SerializeField] private SwarmMetrics metrics;

    [Header("Experiment Timing")]
    [SerializeField] private float stabilizationTime = 8f;
    [SerializeField] private float measurementTime = 12f;
    [SerializeField] private float sampleInterval = 0.5f;
    [SerializeField] private int repetitionsPerCase = 5;
    [SerializeField] private float simulationTimeScale = 3f;

    [Header("Demo Preset")]
    [SerializeField] private float demoStabilizationTime = 2f;
    [SerializeField] private float demoMeasurementTime = 3f;
    [SerializeField] private float demoSampleInterval = 0.5f;
    [SerializeField] private int demoRepetitionsPerCase = 1;
    [SerializeField] private float demoSimulationTimeScale = 5f;

    [Header("Output")]
    [SerializeField] private string outputFilePrefix = "swarm_experiment_results";
    [SerializeField] private bool runOnStart = false;

    [Header("Cases")]
    [SerializeField]
    private List<ExperimentCase> experimentCases = new List<ExperimentCase>
    {
        new ExperimentCase { caseName = "Balanced", separationWeight = 1.5f, alignmentWeight = 1.0f, cohesionWeight = 1.0f },
        new ExperimentCase { caseName = "StrongAlignment", separationWeight = 1.0f, alignmentWeight = 4.0f, cohesionWeight = 1.0f },
        new ExperimentCase { caseName = "StrongCohesion", separationWeight = 1.0f, alignmentWeight = 1.0f, cohesionWeight = 4.0f },
        new ExperimentCase { caseName = "StrongSeparation", separationWeight = 4.0f, alignmentWeight = 1.0f, cohesionWeight = 0.8f },
        new ExperimentCase { caseName = "WeakCohesion", separationWeight = 1.5f, alignmentWeight = 1.0f, cohesionWeight = 0.1f },
        new ExperimentCase { caseName = "LowAlignment", separationWeight = 1.5f, alignmentWeight = 0.1f, cohesionWeight = 1.0f }
    };

    private readonly Stack<ExperimentCase> hiddenCases = new Stack<ExperimentCase>();
    private Vector3 previousWeights;
    private string lastError = "";
    public event System.Action SimulationSettingsChanged;

    private List<ExperimentCase> activeCases;
    private bool wasCancelled;
    private Coroutine activeExperimentCoroutine;
    private float previousTimeScale = 1f;
    private string lastSavedCsvPath = "";
    private int currentCaseIndex = -1;
    private int currentRepetition = 0;

    public bool IsRunning => activeCases != null;
    public int RepetitionsPerCase => repetitionsPerCase;
    public float StabilizationTime => stabilizationTime;
    public float MeasurementTime => measurementTime;
    public float SampleInterval => sampleInterval;
    public float SimulationTimeScale => simulationTimeScale;
    public int CaseCount => experimentCases != null ? experimentCases.Count : 0;
    public int MaxRuntimeCaseCount => 10;
    public string LastSavedCsvPath => lastSavedCsvPath;

    public string StatusText
    {
        get
        {
            if (IsRunning)
            {
                return $"Experiment running: case {currentCaseIndex + 1}/{CaseCount}, repetition {currentRepetition}/{repetitionsPerCase}";
            }

            if (!string.IsNullOrEmpty(lastError))
                return lastError;

            if (wasCancelled)
                return "Experiment cancelled";

            if (!string.IsNullOrEmpty(lastSavedCsvPath))
                return $"Experiment finished. CSV: {lastSavedCsvPath}";

            return "Experiment is not running";
        }
    }

    private void Start()
    {
        NormalizeRuntimeValues();

        if (runOnStart)
            StartExperiments();
    }

    [ContextMenu("Run Experiments")]
    public void StartExperiments()
    {
        if (IsRunning)
        {
            Debug.LogWarning("ExperimentRunner: experiments are already running.");
            return;
        }

        if (!isActiveAndEnabled)
            return;

        if (settings == null || boidManager == null || metrics == null ||
            boidManager.settings != settings || boidManager.boidPrefab == null)
        {
            lastError = "Experiment cannot start. Check the shared Settings, Boid Manager, Boid Prefab and Metrics.";
            Debug.LogError(lastError);
            return;
        }

        NormalizeRuntimeValues();
        if (experimentCases.Exists(item => item == null))
        {
            lastError = "Experiment cannot start. One of the cases is missing.";
            Debug.LogError(lastError);
            return;
        }

        var cases = experimentCases.ConvertAll(item => item.Copy());
        previousWeights = new Vector3(settings.separationWeight, settings.alignmentWeight, settings.cohesionWeight);
        previousTimeScale = Time.timeScale;
        wasCancelled = false;
        lastSavedCsvPath = "";
        lastError = "";
        activeCases = cases;

        var routine = StartCoroutine(RunExperimentsCoroutine(cases));
        if (activeCases == cases)
            activeExperimentCoroutine = routine;
    }

    private void OnDisable()
    {
        CancelExperiments();
    }

    public void CancelExperiments()
    {
        if (!IsRunning)
            return;

        wasCancelled = true;
        if (activeExperimentCoroutine != null)
            StopCoroutine(activeExperimentCoroutine);

        RestoreSimulation();
        Debug.Log("ExperimentRunner: cancelled.");
    }

    private void RestoreSimulation()
    {
        if (!IsRunning)
            return;

        Time.timeScale = previousTimeScale;
        if (settings != null)
        {
            settings.separationWeight = previousWeights.x;
            settings.alignmentWeight = previousWeights.y;
            settings.cohesionWeight = previousWeights.z;
        }
        activeExperimentCoroutine = null;
        currentCaseIndex = -1;
        currentRepetition = 0;
        activeCases = null;
        SimulationSettingsChanged?.Invoke();
    }

    public void StartDemoExperiments()
    {
        if (IsRunning)
            return;

        ApplyDemoPreset();
        StartExperiments();
    }

    public void ApplyDemoPreset()
    {
        if (IsRunning)
            return;

        stabilizationTime = demoStabilizationTime;
        measurementTime = demoMeasurementTime;
        sampleInterval = demoSampleInterval;
        repetitionsPerCase = demoRepetitionsPerCase;
        simulationTimeScale = demoSimulationTimeScale;
        NormalizeRuntimeValues();
    }

    public void ApplyFullPreset()
    {
        if (IsRunning)
            return;

        stabilizationTime = 8f;
        measurementTime = 12f;
        sampleInterval = 0.5f;
        repetitionsPerCase = 5;
        simulationTimeScale = 3f;
        NormalizeRuntimeValues();
    }

    public void SetRepetitionsPerCase(float value)
    {
        if (IsRunning)
            return;

        repetitionsPerCase = Mathf.Clamp(Mathf.RoundToInt(value), 1, 20);
    }

    public void SetStabilizationTime(float value)
    {
        if (IsRunning)
            return;

        stabilizationTime = Mathf.Clamp(value, 0.5f, 60f);
    }

    public void SetMeasurementTime(float value)
    {
        if (IsRunning)
            return;

        measurementTime = Mathf.Clamp(value, 1f, 120f);
    }

    public void SetSampleInterval(float value)
    {
        if (IsRunning)
            return;

        sampleInterval = Mathf.Clamp(value, 0.1f, 10f);
    }

    public void SetSimulationTimeScale(float value)
    {
        if (IsRunning)
            return;

        simulationTimeScale = Mathf.Clamp(value, 1f, 20f);
    }


    public void SetCaseCount(float value)
    {
        if (IsRunning)
            return;

        int newCount = Mathf.Clamp(Mathf.RoundToInt(value), 1, MaxRuntimeCaseCount);
        EnsureCaseListExists();

        while (experimentCases.Count < newCount)
        {
            int index = experimentCases.Count + 1;
            if (hiddenCases.Count > 0)
            {
                experimentCases.Add(hiddenCases.Pop());
                continue;
            }

            experimentCases.Add(new ExperimentCase
            {
                caseName = $"Custom{index}",
                separationWeight = 1.5f,
                alignmentWeight = 1.0f,
                cohesionWeight = 1.0f
            });
        }

        while (experimentCases.Count > newCount)
        {
            int last = experimentCases.Count - 1;
            hiddenCases.Push(experimentCases[last]);
            experimentCases.RemoveAt(last);
        }
    }

    public ExperimentCase GetCase(int index)
    {
        EnsureCaseListExists();
        if (experimentCases.Count == 0)
            SetCaseCount(1);

        index = Mathf.Clamp(index, 0, experimentCases.Count - 1);
        return experimentCases[index];
    }

    public void SetCaseWeights(int index, float separation, float alignment, float cohesion)
    {
        if (IsRunning)
            return;

        ExperimentCase targetCase = GetCase(index);
        targetCase.separationWeight = Mathf.Clamp(separation, 0f, 5f);
        targetCase.alignmentWeight = Mathf.Clamp(alignment, 0f, 5f);
        targetCase.cohesionWeight = Mathf.Clamp(cohesion, 0f, 5f);
    }

    public void SetCaseSeparation(int index, float value)
    {
        if (IsRunning)
            return;

        ExperimentCase targetCase = GetCase(index);
        targetCase.separationWeight = Mathf.Clamp(value, 0f, 5f);
    }

    public void SetCaseAlignment(int index, float value)
    {
        if (IsRunning)
            return;

        ExperimentCase targetCase = GetCase(index);
        targetCase.alignmentWeight = Mathf.Clamp(value, 0f, 5f);
    }

    public void SetCaseCohesion(int index, float value)
    {
        if (IsRunning)
            return;

        ExperimentCase targetCase = GetCase(index);
        targetCase.cohesionWeight = Mathf.Clamp(value, 0f, 5f);
    }

    private void EnsureCaseListExists()
    {
        if (experimentCases == null)
            experimentCases = new List<ExperimentCase>();
    }

    public float EstimateRealDurationSeconds()
    {
        float simulatedDuration = CaseCount * repetitionsPerCase * (stabilizationTime + measurementTime);
        return simulatedDuration / Mathf.Max(0.01f, simulationTimeScale);
    }

    private void NormalizeRuntimeValues()
    {
        repetitionsPerCase = Mathf.Clamp(repetitionsPerCase, 1, 20);
        stabilizationTime = Mathf.Max(0.1f, stabilizationTime);
        measurementTime = Mathf.Max(0.1f, measurementTime);
        sampleInterval = Mathf.Max(0.05f, sampleInterval);
        simulationTimeScale = Mathf.Max(0.01f, simulationTimeScale);
        SetCaseCount(CaseCount <= 0 ? 1 : CaseCount);
    }

    private IEnumerator RunExperimentsCoroutine(List<ExperimentCase> cases)
    {
        int repetitions = repetitionsPerCase;
        float settleSeconds = stabilizationTime;
        float measureSeconds = measurementTime;
        float interval = sampleInterval;
        Time.timeScale = simulationTimeScale;

        StringBuilder csv = new StringBuilder();

        string[] columns =
        {
            "Case",
            "Repetition",
            "SeparationWeight",
            "AlignmentWeight",
            "CohesionWeight",
            "BoidCount",
            "Samples",
            "MeanVelocityAlignment",
            "MeanAveragePairDistance",
            "MeanNearestNeighborDistance",
            "MeanAverageNeighborCount",
            "MeanSwarmSpread"
        };

        csv.AppendLine(string.Join(",", columns));

        try
        {
            for (int caseIndex = 0; caseIndex < cases.Count; caseIndex++)
            {
                currentCaseIndex = caseIndex;
                ExperimentCase experimentCase = cases[caseIndex];

                for (int repetition = 1; repetition <= repetitions; repetition++)
                {
                    currentRepetition = repetition;
                    Debug.Log($"ExperimentRunner: case {caseIndex + 1}/{cases.Count}, repetition {repetition}/{repetitionsPerCase}: {experimentCase.caseName}");

                    ApplyCase(experimentCase);
                    boidManager.ResetBoids();

                    yield return new WaitForSeconds(settleSeconds);

                    Accumulator acc = new Accumulator();
                    float elapsed = 0f;

                    while (elapsed < measureSeconds)
                    {
                        metrics.CalculateMetrics();
                        acc.Add(metrics);

                        yield return new WaitForSeconds(interval);
                        elapsed += interval;
                    }

                    string csvLine = BuildResultLine(experimentCase, repetition, acc, ",");
                    csv.AppendLine(csvLine);
                }
            }

            SaveResults(csv.ToString());
        }
        finally
        {
            if (activeCases == cases)
            {
                if (!wasCancelled && lastSavedCsvPath.Length == 0 && lastError.Length == 0)
                    lastError = "Experiment stopped before the results could be saved.";
                RestoreSimulation();
            }
        }
    }

    private void SaveResults(string csv)
    {
        string temporaryPath = null;
        try
        {
#if UNITY_EDITOR
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
#else
            string directory = Application.persistentDataPath;
#endif
            Directory.CreateDirectory(directory);
            string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string filename = $"{outputFilePrefix}_{timestamp}";
            string csvPath = Path.Combine(directory, filename + ".csv");
            for (int suffix = 2; File.Exists(csvPath); suffix++)
                csvPath = Path.Combine(directory, $"{filename}_{suffix}.csv");

            temporaryPath = Path.Combine(directory, System.Guid.NewGuid().ToString("N") + ".tmp");
            File.WriteAllText(temporaryPath, csv, Encoding.UTF8);
            File.Move(temporaryPath, csvPath);
            temporaryPath = null;
            lastSavedCsvPath = csvPath;
            Debug.Log($"ExperimentRunner: CSV saved to {csvPath}");
        }
        catch (System.Exception ex) when (ex is IOException || ex is System.UnauthorizedAccessException ||
                                          ex is System.ArgumentException || ex is System.NotSupportedException ||
                                          ex is System.Security.SecurityException)
        {
            lastError = $"CSV could not be saved: {ex.Message}";
            Debug.LogError(lastError);
        }
        finally
        {
            if (temporaryPath != null)
            {
                try { File.Delete(temporaryPath); }
                catch (IOException ex) { Debug.LogWarning(ex.Message); }
                catch (System.UnauthorizedAccessException ex) { Debug.LogWarning(ex.Message); }
            }
        }
    }

    private void ApplyCase(ExperimentCase experimentCase)
    {
        settings.separationWeight = experimentCase.separationWeight;
        settings.alignmentWeight = experimentCase.alignmentWeight;
        settings.cohesionWeight = experimentCase.cohesionWeight;
        SimulationSettingsChanged?.Invoke();
    }

    private string BuildResultLine(ExperimentCase experimentCase, int repetition, Accumulator acc, string separator)
    {
        CultureInfo ci = CultureInfo.InvariantCulture;
        int safeSamples = Mathf.Max(1, acc.samples);

        return string.Join(separator,
            Escape(experimentCase.caseName, separator),
            repetition.ToString(ci),
            experimentCase.separationWeight.ToString("F3", ci),
            experimentCase.alignmentWeight.ToString("F3", ci),
            experimentCase.cohesionWeight.ToString("F3", ci),
            metrics.BoidCount.ToString(ci),
            acc.samples.ToString(ci),
            (acc.velocityAlignment / safeSamples).ToString("F6", ci),
            (acc.averagePairDistance / safeSamples).ToString("F6", ci),
            (acc.averageNearestDistance / safeSamples).ToString("F6", ci),
            (acc.averageNeighborCount / safeSamples).ToString("F6", ci),
            (acc.swarmSpread / safeSamples).ToString("F6", ci)
        );
    }

    private string Escape(string value, string separator)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        if (value.Contains(separator) || value.Contains("\"") || value.Contains("\r") || value.Contains("\n"))
            return $"\"{value.Replace("\"", "\"\"")}\"";

        return value;
    }
}
