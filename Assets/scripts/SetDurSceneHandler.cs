// using UnityEngine;
// using UnityEngine.UI;
// using TMPro;
// using UnityEngine.SceneManagement;
// using System.Collections;
// using System.Data;

// public class SetDurSceneHandler : MonoBehaviour
// {
//     [Header("Slide Navigation")]
//     public int currentSlide = 0;
//     public int totalSlides = 6;
//     public Button nextButton;
//     public Button previousButton;
//     public Button saveButton;
//     public Button exitButton;
//     public TextMeshProUGUI slideIndicator;

//     [Header("Mechanism Slides")]
//     public GameObject[] slides;
//     public TextMeshProUGUI[] mechNameTexts;
//     public Slider[] durationSliders;
//     public TextMeshProUGUI[] durationValueTexts;
//     public Toggle[] enabledToggles;
//     public TextMeshProUGUI[] statusTexts;

//     [Header("Mechanism Data")]
//     private string[] mechanisms = new string[] { "WFE", "WURD", "FPS", "HOC", "FME1", "FME2" };
//     private float[] currentDurations = new float[6];
//     private bool[] mechanismEnabled = new bool[6];

//     private const float MAX_ENABLED = 60f;
//     private const float MAX_SHOULD_ENABLE = 40f;
//     private const float MIN_SHOULD_ENABLE = 10f;
//     private const float DEFAULT_DISABLED = 0f;
//     private const float DEFAULT_SHOULD_ENABLE = 10f;

//     private static bool changeScene = false;
//     private string nextScene = "CHMECH";

//     void Start()
//     {
//         PlutoComm.sendHeartbeat();
//         AttachButtonCallback();
//         InitializeData();
//         AttachCallbacks();
//         ShowSlide(0);
//         UpdateUI();
//     }

//     private void AttachButtonCallback()
//     {
//         PlutoComm.OnButtonReleased += OnPlutoButtonReleased;
//     }

//     void Update()
//     {
//         PlutoComm.sendHeartbeat();
//         if (changeScene)
//         {
//             LoadNextScene();
//             changeScene = false;
//         }
//     }

//     private void InitializeData()
//     {
//         for (int i = 0; i < mechanisms.Length; i++)
//         {
//             string mech = mechanisms[i];
//             float prescribedTime = AppData.Instance.userData.mechMoveTimePrsc[mech];

//             if (prescribedTime > 0)
//             {
//                 mechanismEnabled[i] = true;
//                 currentDurations[i] = prescribedTime;
//                 ConfigureSliderForEnabled(i);
//             }
//             else
//             {
//                 mechanismEnabled[i] = false;
//                 currentDurations[i] = DEFAULT_DISABLED;
//                 ConfigureSliderForDisabled(i);
//             }
//         }
//     }

//     private void ConfigureSliderForEnabled(int index)
//     {
//         if (durationSliders[index] != null)
//         {
//             durationSliders[index].minValue = 0;
//             durationSliders[index].maxValue = MAX_ENABLED;
//             durationSliders[index].value = currentDurations[index];
//             durationSliders[index].interactable = true;
//         }
//         if (enabledToggles[index] != null)
//         {
//             enabledToggles[index].isOn = true;
//             enabledToggles[index].interactable = true;
//         }
//         if (statusTexts[index] != null)
//         {
//             statusTexts[index].text = "Enabled";
//             statusTexts[index].color = Color.green;
//         }
//     }

//     private void ConfigureSliderForDisabled(int index)
//     {
//         if (durationSliders[index] != null)
//         {
//             durationSliders[index].minValue = 0;
//             durationSliders[index].maxValue = 0;
//             durationSliders[index].value = 0;
//             durationSliders[index].interactable = false;
//         }
//         if (enabledToggles[index] != null)
//         {
//             enabledToggles[index].isOn = false;
//             enabledToggles[index].interactable = false;
//         }
//         if (statusTexts[index] != null)
//         {
//             statusTexts[index].text = "Disabled";
//             statusTexts[index].color = Color.gray;
//         }
//     }

//     private void AttachCallbacks()
//     {
//         if (nextButton != null)
//             nextButton.onClick.AddListener(OnNextButtonClicked);
//         if (previousButton != null)
//             previousButton.onClick.AddListener(OnPreviousButtonClicked);
//         if (saveButton != null)
//             saveButton.onClick.AddListener(OnSaveButtonClicked);
//         if (exitButton != null)
//             exitButton.onClick.AddListener(OnExitButtonClicked);

//         for (int i = 0; i < durationSliders.Length; i++)
//         {
//             int index = i;
//             if (durationSliders[i] != null)
//             {
//                 durationSliders[i].onValueChanged.AddListener(delegate { OnSliderValueChanged(index); });
//             }
//             if (enabledToggles[i] != null)
//             {
//                 enabledToggles[i].onValueChanged.AddListener(delegate { OnToggleValueChanged(index); });
//             }
//         }
//     }

//     public void OnSliderValueChanged(int index)
//     {
//         currentDurations[index] = durationSliders[index].value;
//         UpdateDurationText(index);
//     }

//     public void OnToggleValueChanged(int index)
//     {
//         mechanismEnabled[index] = enabledToggles[index].isOn;
        
//         if (mechanismEnabled[index])
//         {
//             ConfigureSliderForShouldEnable(index);
//             currentDurations[index] = DEFAULT_SHOULD_ENABLE;
//         }
//         else
//         {
//             ConfigureSliderForDisabled(index);
//             currentDurations[index] = DEFAULT_DISABLED;
//         }
//     }

//     private void ConfigureSliderForShouldEnable(int index)
//     {
//         if (durationSliders[index] != null)
//         {
//             durationSliders[index].minValue = MIN_SHOULD_ENABLE;
//             durationSliders[index].maxValue = MAX_SHOULD_ENABLE;
//             durationSliders[index].value = currentDurations[index];
//             durationSliders[index].interactable = true;
//         }
//         if (enabledToggles[index] != null)
//         {
//             enabledToggles[index].isOn = true;
//             enabledToggles[index].interactable = true;
//         }
//         if (statusTexts[index] != null)
//         {
//             statusTexts[index].text = "Should Enable";
//             statusTexts[index].color = Color.yellow;
//         }
//     }

//     private void UpdateDurationText(int index)
//     {
//         if (durationValueTexts[index] != null)
//         {
//             durationValueTexts[index].text = $"{currentDurations[index]:F0} min";
//         }
//     }

//     private void ShowSlide(int slideIndex)
//     {
//         for (int i = 0; i < slides.Length; i++)
//         {
//             if (slides[i] != null)
//             {
//                 slides[i].SetActive(i == slideIndex);
//             }
//         }
//         currentSlide = slideIndex;
//         UpdateSlideIndicator();
//         UpdateNavigationButtons();
//     }

//     private void UpdateSlideIndicator()
//     {
//         if (slideIndicator != null)
//         {
//             slideIndicator.text = $"Slide {currentSlide + 1} / {totalSlides}";
//         }
//     }

//     private void UpdateNavigationButtons()
//     {
//         if (previousButton != null)
//             previousButton.interactable = currentSlide > 0;
        
//         if (nextButton != null)
//             nextButton.interactable = currentSlide < totalSlides - 1;
//     }

//     private void UpdateUI()
//     {
//         for (int i = 0; i < mechanisms.Length; i++)
//         {
//             if (mechNameTexts[i] != null)
//                 mechNameTexts[i].text = mechanisms[i];
            
//             UpdateDurationText(i);
//         }
//     }

//     private void OnNextButtonClicked()
//     {
//         if (currentSlide < totalSlides - 1)
//         {
//             ShowSlide(currentSlide + 1);
//         }
//     }

//     private void OnPreviousButtonClicked()
//     {
//         if (currentSlide > 0)
//         {
//             ShowSlide(currentSlide - 1);
//         }
//     }

//     private void OnSaveButtonClicked()
//     {
//         SaveDurations();
//         changeScene = true;
//     }

//     private void OnExitButtonClicked()
//     {
//         LoadSummaryScene();
//     }

//     private void SaveDurations()
//     {
//         for (int i = 0; i < mechanisms.Length; i++)
//         {
//             AppData.Instance.userData.mechMoveTimePrsc[mechanisms[i]] = currentDurations[i];
//         }
//         Debug.Log("Durations saved successfully.");
//     }

//     void LoadNextScene()
//     {
//         AppLogger.LogInfo($"Switching scene to '{nextScene}'.");
//         SceneManager.LoadScene(nextScene);
//     }

//     IEnumerator LoadSummaryScene()
//     {
//         AsyncOperation asyncLoad = SceneManager.LoadSceneAsync("SUMM");
//         while (!asyncLoad.isDone)
//         {
//             yield return null;
//         }
//     }

//     private void OnDestroy()
//     {
//         if (ConnectToRobot.isPLUTO)
//         {
//             PlutoComm.OnButtonReleased -= OnPlutoButtonReleased;
//         }
//     }

//     private void OnPlutoButtonReleased()
//     {
//         changeScene = true;
//     }
// }
