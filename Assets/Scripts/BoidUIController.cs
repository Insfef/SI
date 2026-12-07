using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BoidUIController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BoidSettings settings;
    [SerializeField] private BoidManager boidManager;
    [SerializeField] private SwarmMetrics metrics;
    [SerializeField] private ExperimentRunner experimentRunner;

    [Header("Mode")]
    [SerializeField] private TMP_Dropdown simulationModeDropdown;
    [SerializeField] private TMP_Text simulationModeText;

    [Header("Boid Count")]
    [SerializeField] private Slider boidCountSlider;
    [SerializeField] private TMP_Text boidCountText;

    [Header("Neighbourhood")]
    [SerializeField] private Slider neighborRadiusSlider;
    [SerializeField] private TMP_Text neighborRadiusText;

    [SerializeField] private Slider separationRadiusSlider;
    [SerializeField] private TMP_Text separationRadiusText;

    [Header("Weights")]
    [SerializeField] private Slider separationWeightSlider;
    [SerializeField] private TMP_Text separationWeightText;

    [SerializeField] private Slider alignmentWeightSlider;
    [SerializeField] private TMP_Text alignmentWeightText;

    [SerializeField] private Slider cohesionWeightSlider;
    [SerializeField] private TMP_Text cohesionWeightText;

    [Header("Dynamics")]
    [SerializeField] private Slider maxSpeedSlider;
    [SerializeField] private TMP_Text maxSpeedText;

    [SerializeField] private Slider maxForceSlider;
    [SerializeField] private TMP_Text maxForceText;

    [Header("Boundary")]
    [SerializeField] private Slider boundaryStartSlider;
    [SerializeField] private TMP_Text boundaryStartText;

    [SerializeField] private Slider boundaryStrengthSlider;
    [SerializeField] private TMP_Text boundaryStrengthText;

    [Header("Experiment UI")]
    [SerializeField] private Slider experimentRepetitionsSlider;
    [SerializeField] private TMP_Text experimentRepetitionsText;

    [SerializeField] private Slider experimentStabilizationTimeSlider;
    [SerializeField] private TMP_Text experimentStabilizationTimeText;

    [SerializeField] private Slider experimentMeasurementTimeSlider;
    [SerializeField] private TMP_Text experimentMeasurementTimeText;

    [SerializeField] private Slider experimentTimeScaleSlider;
    [SerializeField] private TMP_Text experimentTimeScaleText;

    [SerializeField] private TMP_Text experimentStatusText;

    [Header("Buttons")]
    [SerializeField] private Button resetButton;

    [Header("Panels")]
    [SerializeField] private GameObject simulationPanel;
    [SerializeField] private GameObject experimentPanel;
    [SerializeField] private bool showSimulationPanelOnStart = true;

    [Header("Experiment Cases")]
    [SerializeField] private Slider experimentCaseCountSlider;
    [SerializeField] private TMP_Text experimentCaseCountText;

    [SerializeField] private TMP_Dropdown experimentCaseDropdown;

    [SerializeField] private Slider experimentCaseSeparationSlider;
    [SerializeField] private TMP_Text experimentCaseSeparationText;

    [SerializeField] private Slider experimentCaseAlignmentSlider;
    [SerializeField] private TMP_Text experimentCaseAlignmentText;

    [SerializeField] private Slider experimentCaseCohesionSlider;
    [SerializeField] private TMP_Text experimentCaseCohesionText;

    [Header("Metrics")]

    [SerializeField] private TMP_Text metricsText;

    private int selectedExperimentCaseIndex = 0;
    private readonly List<Selectable> lockedControls = new List<Selectable>();
    private bool inputsLocked;
    private bool ExperimentIsRunning => experimentRunner != null && experimentRunner.IsRunning;

    private void Start()
    {
        if (settings == null)
        {
            Debug.LogError("BoidUIController: Settings is not assigned!");
            return;
        }

        InitModeDropdown();
        InitBoidCountControls();
        InitParameterSliders();
        InitBoundarySliders();
        InitExperimentControls();
        InitExperimentCaseControls();
        ApplyPanelState(showSimulationPanelOnStart);
        UpdateModeText();
        if (experimentRunner != null)
            experimentRunner.SimulationSettingsChanged += RefreshSimulationControls;
        RefreshSimulationControls();
    }

    private void OnDestroy()
    {
        if (experimentRunner != null)
            experimentRunner.SimulationSettingsChanged -= RefreshSimulationControls;
        SetConfigurationLocked(false);
    }

    private void RefreshSimulationControls()
    {
        SetConfigurationLocked(ExperimentIsRunning);
        SetSliderValueWithoutNotify(separationWeightSlider, settings.separationWeight);
        SetSliderValueWithoutNotify(alignmentWeightSlider, settings.alignmentWeight);
        SetSliderValueWithoutNotify(cohesionWeightSlider, settings.cohesionWeight);
        if (separationWeightText != null)
            separationWeightText.text = $"Separation: {settings.separationWeight:F2}";
        if (alignmentWeightText != null)
            alignmentWeightText.text = $"Alignment: {settings.alignmentWeight:F2}";
        if (cohesionWeightText != null)
            cohesionWeightText.text = $"Cohesion: {settings.cohesionWeight:F2}";
        UpdateExperimentStatusText();
    }

    private void SetConfigurationLocked(bool locked)
    {
        if (inputsLocked == locked)
            return;

        inputsLocked = locked;
        if (!locked)
        {
            foreach (Selectable control in lockedControls)
                if (control != null)
                    control.interactable = true;
            lockedControls.Clear();
            return;
        }

        Selectable[] parameters =
        {
            simulationModeDropdown, boidCountSlider, neighborRadiusSlider, separationRadiusSlider,
            separationWeightSlider, alignmentWeightSlider, cohesionWeightSlider, maxSpeedSlider,
            maxForceSlider, boundaryStartSlider, boundaryStrengthSlider, experimentRepetitionsSlider,
            experimentStabilizationTimeSlider, experimentMeasurementTimeSlider, experimentTimeScaleSlider,
            experimentCaseCountSlider, experimentCaseDropdown, experimentCaseSeparationSlider,
            experimentCaseAlignmentSlider, experimentCaseCohesionSlider
        };
        foreach (Selectable control in parameters)
        {
            if (control == null || !control.interactable)
                continue;
            lockedControls.Add(control);
            control.interactable = false;
        }
    }

    private void Update()
    {
        UpdateMetricsText();
        UpdateExperimentStatusText();
        UpdateResetButtonState();
    }

    private void InitModeDropdown()
    {
        if (simulationModeDropdown == null || boidManager == null)
            return;

        simulationModeDropdown.ClearOptions();
        simulationModeDropdown.AddOptions(new System.Collections.Generic.List<string> { "2D", "3D" });
        simulationModeDropdown.value = boidManager.Is3D ? 1 : 0;
        simulationModeDropdown.RefreshShownValue();
        simulationModeDropdown.onValueChanged.AddListener(OnSimulationModeChanged);
    }

    private void InitBoidCountControls()
    {
        if (boidManager == null || boidCountSlider == null)
            return;

        boidCountSlider.minValue = 10;
        boidCountSlider.maxValue = 300;
        boidCountSlider.wholeNumbers = true;
        boidCountSlider.value = boidManager.boidCount;

        UpdateBoidCountText(boidManager.boidCount);
        boidCountSlider.onValueChanged.AddListener(OnBoidCountChanged);
    }

    private void InitParameterSliders()
    {
        InitSlider(neighborRadiusSlider, neighborRadiusText,
            settings.neighborRadius, 0.5f, 30f, "Neighbour radius: {0:F1}");

        InitSlider(separationRadiusSlider, separationRadiusText,
            settings.separationRadius, 0.1f, 15f, "Separation radius: {0:F1}");

        InitSlider(separationWeightSlider, separationWeightText,
            settings.separationWeight, 0f, 5f, "Separation: {0:F2}");

        InitSlider(alignmentWeightSlider, alignmentWeightText,
            settings.alignmentWeight, 0f, 5f, "Alignment: {0:F2}");

        InitSlider(cohesionWeightSlider, cohesionWeightText,
            settings.cohesionWeight, 0f, 5f, "Cohesion: {0:F2}");

        InitSlider(maxSpeedSlider, maxSpeedText,
            settings.maxSpeed, 0.1f, 20f, "Speed: {0:F1}");

        InitSlider(maxForceSlider, maxForceText,
            settings.maxForce, 0.01f, 50f, "Steering Force: {0:F1}");

        if (neighborRadiusSlider != null)
            neighborRadiusSlider.onValueChanged.AddListener(OnNeighborRadiusChanged);
        if (separationRadiusSlider != null)
            separationRadiusSlider.onValueChanged.AddListener(OnSeparationRadiusChanged);

        if (separationWeightSlider != null)
            separationWeightSlider.onValueChanged.AddListener(OnSeparationWeightChanged);
        if (alignmentWeightSlider != null)
            alignmentWeightSlider.onValueChanged.AddListener(OnAlignmentWeightChanged);
        if (cohesionWeightSlider != null)
            cohesionWeightSlider.onValueChanged.AddListener(OnCohesionWeightChanged);

        if (maxSpeedSlider != null)
            maxSpeedSlider.onValueChanged.AddListener(OnMaxSpeedChanged);
        if (maxForceSlider != null)
            maxForceSlider.onValueChanged.AddListener(OnMaxForceChanged);
    }

    private void InitBoundarySliders()
    {
        if (boidManager == null)
            return;

        InitSlider(boundaryStartSlider, boundaryStartText,
            boidManager.boundaryStart, 0.1f, 0.95f, "Boundary start: {0:F2}");

        InitSlider(boundaryStrengthSlider, boundaryStrengthText,
            boidManager.boundaryStrength, 0.1f, 10f, "Boundary strength: {0:F1}");

        if (boundaryStartSlider != null)
            boundaryStartSlider.onValueChanged.AddListener(OnBoundaryStartChanged);

        if (boundaryStrengthSlider != null)
            boundaryStrengthSlider.onValueChanged.AddListener(OnBoundaryStrengthChanged);
    }


    private void InitExperimentControls()
    {
        if (experimentRunner == null)
            return;

        InitSlider(experimentRepetitionsSlider, experimentRepetitionsText,
            experimentRunner.RepetitionsPerCase, 1f, 10f, "Repetitions: {0:F0}");

        InitSlider(experimentStabilizationTimeSlider, experimentStabilizationTimeText,
            experimentRunner.StabilizationTime, 1f, 20f, "Stabilization: {0:F1}s");

        InitSlider(experimentMeasurementTimeSlider, experimentMeasurementTimeText,
            experimentRunner.MeasurementTime, 1f, 30f, "Measurement: {0:F1}s");

        InitSlider(experimentTimeScaleSlider, experimentTimeScaleText,
            experimentRunner.SimulationTimeScale, 1f, 10f, "Time scale: {0:F1}x");

        if (experimentRepetitionsSlider != null)
        {
            experimentRepetitionsSlider.wholeNumbers = true;
            experimentRepetitionsSlider.onValueChanged.AddListener(OnExperimentRepetitionsChanged);
        }

        if (experimentStabilizationTimeSlider != null)
            experimentStabilizationTimeSlider.onValueChanged.AddListener(OnExperimentStabilizationTimeChanged);

        if (experimentMeasurementTimeSlider != null)
            experimentMeasurementTimeSlider.onValueChanged.AddListener(OnExperimentMeasurementTimeChanged);

        if (experimentTimeScaleSlider != null)
            experimentTimeScaleSlider.onValueChanged.AddListener(OnExperimentTimeScaleChanged);

        UpdateExperimentStatusText();
    }

    private void InitExperimentCaseControls()
    {
        if (experimentRunner == null)
            return;

        if (experimentCaseCountSlider != null)
        {
            experimentCaseCountSlider.minValue = 1;
            experimentCaseCountSlider.maxValue = experimentRunner.MaxRuntimeCaseCount;
            experimentCaseCountSlider.wholeNumbers = true;
            experimentCaseCountSlider.value = experimentRunner.CaseCount;
            experimentCaseCountSlider.onValueChanged.AddListener(OnExperimentCaseCountChanged);
        }

        InitSlider(experimentCaseSeparationSlider, experimentCaseSeparationText,
            1.5f, 0f, 5f, "Case separation: {0:F2}");

        InitSlider(experimentCaseAlignmentSlider, experimentCaseAlignmentText,
            1.0f, 0f, 5f, "Case alignment: {0:F2}");

        InitSlider(experimentCaseCohesionSlider, experimentCaseCohesionText,
            1.0f, 0f, 5f, "Case cohesion: {0:F2}");

        if (experimentCaseSeparationSlider != null)
            experimentCaseSeparationSlider.onValueChanged.AddListener(OnExperimentCaseSeparationChanged);
        if (experimentCaseAlignmentSlider != null)
            experimentCaseAlignmentSlider.onValueChanged.AddListener(OnExperimentCaseAlignmentChanged);
        if (experimentCaseCohesionSlider != null)
            experimentCaseCohesionSlider.onValueChanged.AddListener(OnExperimentCaseCohesionChanged);

        RefreshExperimentCaseDropdown();
        RefreshSelectedExperimentCaseControls();
    }

    private void RefreshExperimentCaseDropdown()
    {
        if (experimentCaseDropdown == null || experimentRunner == null)
            return;

        experimentCaseDropdown.onValueChanged.RemoveListener(OnExperimentCaseSelectionChanged);
        experimentCaseDropdown.ClearOptions();

        System.Collections.Generic.List<string> options = new System.Collections.Generic.List<string>();
        for (int i = 0; i < experimentRunner.CaseCount; i++)
            options.Add($"Case {i + 1}");

        experimentCaseDropdown.AddOptions(options);
        selectedExperimentCaseIndex = Mathf.Clamp(selectedExperimentCaseIndex, 0, Mathf.Max(0, experimentRunner.CaseCount - 1));
        experimentCaseDropdown.value = selectedExperimentCaseIndex;
        experimentCaseDropdown.RefreshShownValue();
        experimentCaseDropdown.onValueChanged.AddListener(OnExperimentCaseSelectionChanged);
    }

    private void RefreshSelectedExperimentCaseControls()
    {
        if (experimentRunner == null || experimentRunner.CaseCount == 0)
            return;

        selectedExperimentCaseIndex = Mathf.Clamp(selectedExperimentCaseIndex, 0, experimentRunner.CaseCount - 1);
        ExperimentRunner.ExperimentCase selectedCase = experimentRunner.GetCase(selectedExperimentCaseIndex);

        SetSliderValueWithoutNotify(experimentCaseSeparationSlider, selectedCase.separationWeight);
        SetSliderValueWithoutNotify(experimentCaseAlignmentSlider, selectedCase.alignmentWeight);
        SetSliderValueWithoutNotify(experimentCaseCohesionSlider, selectedCase.cohesionWeight);

        UpdateSelectedCaseTexts(selectedCase);

        if (experimentCaseCountText != null)
            experimentCaseCountText.text = $"Cases: {experimentRunner.CaseCount}";
    }

    private void SetSliderValueWithoutNotify(Slider slider, float value)
    {
        if (slider == null)
            return;

        slider.SetValueWithoutNotify(Mathf.Clamp(value, slider.minValue, slider.maxValue));
    }

    private void UpdateSelectedCaseTexts(ExperimentRunner.ExperimentCase selectedCase)
    {
        if (experimentCaseSeparationText != null)
            experimentCaseSeparationText.text = $"Case separation: {selectedCase.separationWeight:F2}";
        if (experimentCaseAlignmentText != null)
            experimentCaseAlignmentText.text = $"Case alignment: {selectedCase.alignmentWeight:F2}";
        if (experimentCaseCohesionText != null)
            experimentCaseCohesionText.text = $"Case cohesion: {selectedCase.cohesionWeight:F2}";
    }

    private void InitSlider(Slider slider, TMP_Text valueText, float value, float min, float max, string format)
    {
        if (slider == null)
            return;

        slider.minValue = min;
        slider.maxValue = max;
        slider.value = Mathf.Clamp(value, min, max);

        if (valueText != null)
            valueText.text = string.Format(format, slider.value);
    }

    private void OnSimulationModeChanged(int value)
    {
        if (ExperimentIsRunning || boidManager == null)
            return;

        boidManager.SetSimulationMode(value);
        UpdateModeText();
    }

    private void OnBoidCountChanged(float value)
    {
        if (ExperimentIsRunning || boidManager == null)
            return;

        int newCount = Mathf.RoundToInt(value);
        UpdateBoidCountText(newCount);
        boidManager.SetBoidCount(newCount);
    }

    private void UpdateBoidCountText(int count)
    {
        if (boidCountText != null)
            boidCountText.text = $"Boids: {count}";
    }

    private void OnNeighborRadiusChanged(float value)
    {
        if (ExperimentIsRunning)
            return;

        settings.neighborRadius = value;
        if (neighborRadiusText != null)
            neighborRadiusText.text = $"Neighbour radius: {value:F1}";
    }

    private void OnSeparationRadiusChanged(float value)
    {
        if (ExperimentIsRunning)
            return;

        settings.separationRadius = value;
        if (separationRadiusText != null)
            separationRadiusText.text = $"Separation radius: {value:F1}";
    }

    private void OnMaxSpeedChanged(float value)
    {
        if (ExperimentIsRunning)
            return;

        settings.maxSpeed = value;
        settings.minSpeed = value * 0.4f;
        if (maxSpeedText != null)
            maxSpeedText.text = $"Speed: {value:F1}";
    }

    private void OnMaxForceChanged(float value)
    {
        if (ExperimentIsRunning)
            return;

        settings.maxForce = value;
        if (maxForceText != null)
            maxForceText.text = $"Steering Force: {value:F1}";
    }

    private void OnSeparationWeightChanged(float value)
    {
        if (ExperimentIsRunning)
            return;

        settings.separationWeight = value;
        if (separationWeightText != null)
            separationWeightText.text = $"Separation: {value:F2}";
    }

    private void OnAlignmentWeightChanged(float value)
    {
        if (ExperimentIsRunning)
            return;

        settings.alignmentWeight = value;
        if (alignmentWeightText != null)
            alignmentWeightText.text = $"Alignment: {value:F2}";
    }

    private void OnCohesionWeightChanged(float value)
    {
        if (ExperimentIsRunning)
            return;

        settings.cohesionWeight = value;
        if (cohesionWeightText != null)
            cohesionWeightText.text = $"Cohesion: {value:F2}";
    }

    private void OnBoundaryStartChanged(float value)
    {
        if (ExperimentIsRunning || boidManager == null)
            return;

        boidManager.boundaryStart = value;
        if (boundaryStartText != null)
            boundaryStartText.text = $"Boundary start: {value:F2}";
    }

    private void OnBoundaryStrengthChanged(float value)
    {
        if (ExperimentIsRunning || boidManager == null)
            return;

        boidManager.boundaryStrength = value;
        if (boundaryStrengthText != null)
            boundaryStrengthText.text = $"Boundary strength: {value:F1}";
    }


    private void OnExperimentRepetitionsChanged(float value)
    {
        if (experimentRunner == null)
            return;

        experimentRunner.SetRepetitionsPerCase(value);
        if (experimentRepetitionsText != null)
            experimentRepetitionsText.text = $"Repetitions: {experimentRunner.RepetitionsPerCase}";
        UpdateExperimentStatusText();
    }

    private void OnExperimentStabilizationTimeChanged(float value)
    {
        if (experimentRunner == null)
            return;

        experimentRunner.SetStabilizationTime(value);
        if (experimentStabilizationTimeText != null)
            experimentStabilizationTimeText.text = $"Stabilization: {experimentRunner.StabilizationTime:F1}s";
        UpdateExperimentStatusText();
    }

    private void OnExperimentMeasurementTimeChanged(float value)
    {
        if (experimentRunner == null)
            return;

        experimentRunner.SetMeasurementTime(value);
        if (experimentMeasurementTimeText != null)
            experimentMeasurementTimeText.text = $"Measurement: {experimentRunner.MeasurementTime:F1}s";
        UpdateExperimentStatusText();
    }

    private void OnExperimentTimeScaleChanged(float value)
    {
        if (experimentRunner == null)
            return;

        experimentRunner.SetSimulationTimeScale(value);
        if (experimentTimeScaleText != null)
            experimentTimeScaleText.text = $"Time scale: {experimentRunner.SimulationTimeScale:F1}x";
        UpdateExperimentStatusText();
    }

    private void OnExperimentCaseCountChanged(float value)
    {
        if (experimentRunner == null)
            return;

        experimentRunner.SetCaseCount(value);

        selectedExperimentCaseIndex = Mathf.Clamp(selectedExperimentCaseIndex, 0, Mathf.Max(0, experimentRunner.CaseCount - 1));

        if (experimentCaseCountText != null)
            experimentCaseCountText.text = $"Cases: {experimentRunner.CaseCount}";

        RefreshExperimentCaseDropdown();
        RefreshSelectedExperimentCaseControls();
        UpdateExperimentStatusText();
    }

    private void OnExperimentCaseSelectionChanged(int value)
    {
        selectedExperimentCaseIndex = value;
        RefreshSelectedExperimentCaseControls();
    }

    private void OnExperimentCaseSeparationChanged(float value)
    {
        if (experimentRunner == null)
            return;

        experimentRunner.SetCaseSeparation(selectedExperimentCaseIndex, value);
        RefreshSelectedExperimentCaseControls();
    }

    private void OnExperimentCaseAlignmentChanged(float value)
    {
        if (experimentRunner == null)
            return;

        experimentRunner.SetCaseAlignment(selectedExperimentCaseIndex, value);
        RefreshSelectedExperimentCaseControls();
    }

    private void OnExperimentCaseCohesionChanged(float value)
    {
        if (experimentRunner == null)
            return;

        experimentRunner.SetCaseCohesion(selectedExperimentCaseIndex, value);
        RefreshSelectedExperimentCaseControls();
    }

    private void UpdateModeText()
    {
        if (simulationModeText != null && boidManager != null)
            simulationModeText.text = boidManager.Is3D ? "Mode: 3D" : "Mode: 2D";
    }

    private void UpdateMetricsText()
    {
        if (metricsText == null || metrics == null)
            return;

        metricsText.text =
            $"Metrics\n" +
            $"Alignment: {metrics.VelocityAlignment:F3}\n" +
            $"Nearest dist.: {metrics.AverageNearestNeighborDistance:F2}\n" +
            $"Neighbours: {metrics.AverageNeighborCount:F2}\n" +
            $"Spread: {metrics.SwarmSpread:F2}";
    }


    private void UpdateExperimentStatusText()
    {
        if (experimentStatusText == null || experimentRunner == null)
            return;

        float estimatedSeconds = experimentRunner.EstimateRealDurationSeconds();
        experimentStatusText.text =
            $"Experiment\n" +
            $"Estimated: {estimatedSeconds:F0}s\n" +
            experimentRunner.StatusText;
    }

    private void RefreshExperimentSlidersFromRunner()
    {
        if (experimentRunner == null)
            return;

        SetSliderValueWithoutNotify(experimentRepetitionsSlider, experimentRunner.RepetitionsPerCase);
        SetSliderValueWithoutNotify(experimentStabilizationTimeSlider, experimentRunner.StabilizationTime);
        SetSliderValueWithoutNotify(experimentMeasurementTimeSlider, experimentRunner.MeasurementTime);
        SetSliderValueWithoutNotify(experimentTimeScaleSlider, experimentRunner.SimulationTimeScale);

        if (experimentRepetitionsText != null)
            experimentRepetitionsText.text = $"Repetitions: {experimentRunner.RepetitionsPerCase}";
        if (experimentStabilizationTimeText != null)
            experimentStabilizationTimeText.text = $"Stabilization: {experimentRunner.StabilizationTime:F1}s";
        if (experimentMeasurementTimeText != null)
            experimentMeasurementTimeText.text = $"Measurement: {experimentRunner.MeasurementTime:F1}s";
        if (experimentTimeScaleText != null)
            experimentTimeScaleText.text = $"Time scale: {experimentRunner.SimulationTimeScale:F1}x";

        SetSliderValueWithoutNotify(experimentCaseCountSlider, experimentRunner.CaseCount);
        RefreshExperimentCaseDropdown();
        RefreshSelectedExperimentCaseControls();

        UpdateExperimentStatusText();
    }

    public void ShowSimulationPanel()
    {
        ApplyPanelState(true);
    }

    public void ShowExperimentPanel()
    {
        ApplyPanelState(false);
    }

    public void TogglePanels()
    {
        bool showSimulation = true;

        if (simulationPanel != null)
            showSimulation = !simulationPanel.activeSelf;

        ApplyPanelState(showSimulation);
    }

    private void ApplyPanelState(bool showSimulation)
    {
        if (simulationPanel != null)
            simulationPanel.SetActive(showSimulation);

        if (experimentPanel != null)
            experimentPanel.SetActive(!showSimulation);
    }

    private void UpdateResetButtonState()
    {
        if (resetButton == null)
            return;

        // Reset is always available. If an experiment is running, pressing Reset cancels it first.
        resetButton.interactable = true;
    }

    public void OnResetButtonClicked()
    {
        if (experimentRunner != null && experimentRunner.IsRunning)
            experimentRunner.CancelExperiments();

        if (boidManager != null)
            boidManager.ResetBoids();
    }

    public void OnRunExperimentsButtonClicked()
    {
        if (experimentRunner != null)
            experimentRunner.StartExperiments();
    }

    public void OnRunDemoExperimentsButtonClicked()
    {
        if (experimentRunner == null || ExperimentIsRunning)
            return;

        experimentRunner.ApplyDemoPreset();
        RefreshExperimentSlidersFromRunner();
        experimentRunner.StartExperiments();
    }

    public void OnApplyDemoExperimentPresetButtonClicked()
    {
        if (experimentRunner == null || ExperimentIsRunning)
            return;

        experimentRunner.ApplyDemoPreset();
        RefreshExperimentSlidersFromRunner();
    }

    public void OnApplyFullExperimentPresetButtonClicked()
    {
        if (experimentRunner == null || ExperimentIsRunning)
            return;

        experimentRunner.ApplyFullPreset();
        RefreshExperimentSlidersFromRunner();
    }

    public void OnQuitButtonClicked()
    {
        Application.Quit();
    }
}
