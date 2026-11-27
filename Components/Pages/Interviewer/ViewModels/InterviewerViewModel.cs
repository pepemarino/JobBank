using JobBank.Management;
using JobBank.Management.Abstraction;
using JobBank.Management.Interview;
using JobBank.ModelsDTO;
using JobBank.Services.Abstraction;
using JobBank.StartUpServices;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using System.Text.Json;

namespace JobBank.Components.Pages.Interviewer.ViewModels
{
    public partial class InterviewerViewModel : IInterviewerViewModel
    {
        private readonly IJobPostService _jobPostService;
        private readonly IProtectedLocalStoreService<InterviewState> _interviewStateStore;
        private readonly IProtectedLocalStoreService<List<ChatMessage>> _interviewMessagesStore;
        private readonly IInterviewLLMService _llmInterviewService;
        private readonly IInterviewService _interviewService;
        private readonly IConfiguration _appsettings;
        private readonly IIdentityService _identityService;
        private readonly ILogger<InterviewerViewModel> _logger;
        private readonly TrainerChannel Channel;
        private readonly IUserSettingService _userSettings;
        private readonly PrompService _prompService;

        public InterviewerViewModel(
            IJobPostService jobPostService,
            IProtectedLocalStoreService<InterviewState> interviewStateStore,
            IInterviewLLMService llmInterviewService,
            PrompService prompService,
            IConfiguration appsettings,
            IInterviewService interviewService,
            IIdentityService identityService,
            IProtectedLocalStoreService<List<ChatMessage>> interviewMessagesStore,
            TrainerChannel channel,
            ILogger<InterviewerViewModel> logger,
            IUserSettingService userSettings)
        {
            _jobPostService = jobPostService;
            _interviewStateStore = interviewStateStore;
            _llmInterviewService = llmInterviewService;
            _appsettings = appsettings;
            maxQuestions = _appsettings.GetValue<int>("Interview:InterviewMaxQuestion", 3);

            _prompService = prompService;
            _interviewService = interviewService;
            _identityService = identityService;
            _interviewMessagesStore = interviewMessagesStore;
            Channel = channel;
            _logger = logger;
            _userSettings = userSettings;
        }

        #region Interview State Tracking

        private List<string> CoveredTopics { get; set; } = new();
        private List<string> WeakAreas { get; set; } = new();
        private List<EvaluationResult> Evaluations { get; set; } = new();

        #endregion Interview State Tracking

        #region Interview State Tracking - Tutor Mode Properties

        private bool IsGuidedTutorModeEnabled { get; set; }
        private bool IsCurrentlyTutoring { get; set; } = false;
        private string RetestTopic { get; set; } = string.Empty;

        #endregion Interview State Tracking - Tutor Mode Properties

        #region View Model Properties

        /// <summary>
        /// List of all messages in the conversation, including both user answers and interviewer questions.
        /// </summary>
        public List<ChatMessage> History { get; set; } = new();

        public string Title { get; set; } = InterviewRole.Interviewer.ToString();

        [SupplyParameterFromQuery]
        public int JobPostId { get; set; }
        public string InterviewAgentQuestion { get; set; } = string.Empty;

        [SupplyParameterFromForm]
        public string? InterviewAnswer { get; set; }
        public bool IsProcessing { get; set; }

        public bool IsJobDescriptionAvailable { get; set; } = false;

        public bool IsHydrated { get; set; } = false;

        public string? ResponseMessage { get; set; }

        public string CompanyName { get; set; } = string.Empty;

        public string JobTitle { get; set; } = string.Empty;
        public string JobDescription { get; set; } = string.Empty;

        public event Action? OnRequestUIUpdate;

        public int QuestionCount { get; set; } = 0;

        public int QuestionMax => maxQuestions;

        public string QuestionTopic { get; set; } = string.Empty;

        public bool IsInterviewCompleted => QuestionCount >= maxQuestions;

        public bool RequestScrollToBottom { get; set; }

        public string QuestionProgressCounter
        {
            get
            {
                if (IsInterviewCompleted)
                {
                    InterviewAgentQuestion = string.Empty;
                    return $"{QuestionMax}/{QuestionMax} Interview is complete — Score " +
                        $"{Evaluations.Sum(e => e.Score * e.Weight).ToString("0.00")} of {Evaluations.Sum(e => e.Weight).ToString("0.00")}" +
                        $" — Duration (hh:mm:ss) {Duration.ToString(@"hh\:mm\:ss")}";
                }
                return $"{QuestionCount + 1}/{QuestionMax} ";
            }
        }

        #endregion View Model Properties

        #region Answer Processing

        public async Task ProcessAnswerAsync(MouseEventArgs args)
        {
            await AnswerProcessingAsync($"Answer submitted (button clicked) : {InterviewAnswer}");
        }

        private async Task AnswerProcessingAsync(string message)
        {
            if (string.IsNullOrWhiteSpace(InterviewAnswer) || IsInterviewCompleted) return;

            History.Add(new ChatMessage(InterviewRole.Interviewer.ToString(), InterviewAgentQuestion, DateTime.Now));
            History.Add(new ChatMessage(InterviewRole.User.ToString(), InterviewAnswer, DateTime.Now));

            RequestScrollToBottom = true;
            var userId = await _identityService.GetUserIdAsync();
            var userSettings = await _userSettings.GetUserSettingAsync(userId!);

            var userResponse = new UserJobApplicantDTO
            {
                JobDescription = JobDescription,
                UserAnswer = InterviewAnswer,
                QuestionTopic = QuestionTopic,
                History = History,
                WeakAreas = WeakAreas,
                CoveredTopics = CoveredTopics,
                Evaluations = Evaluations,
                UserId = userId
            };

            InterviewAnswer = string.Empty;
            IsProcessing = true;            

            try
            {
                var llmResponse = await _llmInterviewService.GetInterviewerAnalysisAsync(userResponse, InterviewPrompt);
                if(llmResponse == null)
                {
                    _logger.LogWarning("LLM service returned null response for JobPostId: {JobPostId}", JobPostId);
                    ResponseMessage = "Sorry, something went wrong with processing your answer. Please try again.";
                    return;
                }

                InterviewAgentQuestion = llmResponse.AgentQuestion;
                QuestionTopic = llmResponse.QuestionTopic;
                CoveredTopics = llmResponse.CoveredTopics;
                WeakAreas = llmResponse.WeakAreas;

                if (llmResponse.Evaluation != null
                    && !Evaluations.Any(e => e.Equals(llmResponse.Evaluation)))
                    Evaluations.Add(llmResponse.Evaluation!);

                QuestionCount++;

                if (IsInterviewCompleted)
                {                    
                    ResponseMessage = "Interview completed. Thank you for your time!";
                    
                    var metadata = new InterviewMetadata
                    {
                        CoveredTopics = CoveredTopics,
                        WeakAreas = WeakAreas,
                        Evaluations = Evaluations
                    };

                    var interviewDto = new InterviewDTO
                    {
                        JobPostId = JobPostId,
                        UserId = userId,
                        Prompt = InterviewPrompt,
                        CreatedDateUtc = DateTime.UtcNow,
                        StartedAtUtc = History.Min(m => m.Timestamp),
                        CompletedAtUtc = History.Max(m => m.Timestamp),
                        ScoreMax = Evaluations.Sum(e => e.Weight),
                        ScoreTotal = (decimal)Evaluations.Sum(e => e.Score * e.Weight),
                        NumberOfQuestions = maxQuestions,
                        IsCompleted = IsInterviewCompleted,
                        Passed = Evaluations.All(e => e.Passed),
                        Result = JsonSerializer.Serialize(metadata),
                        EvaluationResults = Evaluations
                    };

                    await _interviewService.AddInterviewAsync(interviewDto);

                    await Channel.Writer.WriteAsync(new TrainerRequest(interviewDto.Id, userId));

                    await _interviewStateStore.ClearAsync($"interview-state-{JobPostId}");
                    await _interviewMessagesStore.SaveAsync($"interview-messages-{interviewDto.Id}-{JobPostId}", History);

                    _logger.LogInformation("Interview completed for JobPostId: {JobPostId}, UserId: {UserId}, Score: {Score}/{MaxScore}",
                        JobPostId, userId, Evaluations.Sum(e => e.Score * e.Weight), Evaluations.Sum(e => e.Weight));

                    return;
                }
                                                
                await SaveToBrowserInterviewStateAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing answer for JobPostId: {JobPostId}, QuestionCount: {QuestionCount}", 
                    JobPostId, QuestionCount);
                ResponseMessage = "An unexpected error occurred. Please try again.";
            }
            finally
            {
                IsProcessing = false;
                OnRequestUIUpdate?.Invoke();                
            }
        }

        private TimeSpan Duration
        {
            get
            {
                if (History.Any())
                {
                    var first = History.Min(m => m.Timestamp);
                    var last = History.Max(m => m.Timestamp);

                    return last >= first ? last - first : TimeSpan.Zero;
                }
                else
                {
                    return TimeSpan.Zero;
                }
            }
        }

        #endregion Answer Processing

        #region Initialization and State Management

        /// <summary>
        /// Note: Do not call this method in the constructor or from InitializeAsync, 
        /// because it needs to be called after the component has rendered at least once.
        /// It sounds nuts but it's because we need to ensure that the JS interop is ready
        /// </summary>
        /// <returns></returns>
        public async Task RestoreFromBrowserAsync()
        {
            var state = await _interviewStateStore.LoadAsync($"interview-state-{JobPostId}");
            if (state != null && _prompService.DisableBrowserStorage)
            {
                await _interviewStateStore.ClearAsync($"interview-state-{JobPostId}");
                _logger.LogInformation("Cleared browser storage for JobPostId: {JobPostId} (DisableBrowserStorage is true)", JobPostId);
                return;
            }

            if (state is null) 
            {
                _logger.LogDebug("No persisted interview state found for JobPostId: {JobPostId}", JobPostId);
                return;
            }

            if (state.JobPostId != JobPostId) 
            {
                _logger.LogWarning("JobPostId mismatch in persisted state. Expected: {Expected}, Found: {Found}", JobPostId, state.JobPostId);
                return;
            }

            JobPostId = state.JobPostId;
            History = state.History;
            JobDescription = state.JobDescription;
            QuestionCount = state.QuestionCount;
            CoveredTopics = state.CoveredTopics;
            WeakAreas = state.WeakAreas;
            Evaluations = state.Evaluations;
            
            IsJobDescriptionAvailable = !string.IsNullOrEmpty(JobDescription);
            _logger.LogInformation("Restored interview state from browser storage for JobPostId: {JobPostId}, Question: {QuestionCount}/{MaxQuestions}",
                JobPostId, QuestionCount, maxQuestions);
        }

        private async Task SaveToBrowserInterviewStateAsync()
        {
            var state = new InterviewState
            {
                JobPostId = JobPostId,
                JobDescription = JobDescription,
                History = History,
                CoveredTopics = CoveredTopics,
                WeakAreas = WeakAreas,
                Evaluations = Evaluations,
                QuestionCount = QuestionCount,
                IsFinished = QuestionCount > maxQuestions
            };
            await _interviewStateStore.SaveAsync($"interview-state-{JobPostId}", state);
        }

        #endregion Initialization and State Management

        #region Component Initialization

        public async Task InitializeAsync()
        {
            if (JobPostId <= 0) 
            {
                _logger.LogWarning("InitializeAsync called with invalid JobPostId: {JobPostId}", JobPostId);
                return;
            }

            try
            {                   
                IsProcessing = true;
                ResponseMessage = string.Empty;
                var jobPost = await _jobPostService.GetJobPostByIdAsync(JobPostId);
                if (jobPost == null)
                {
                    _logger.LogWarning("Job post not found for JobPostId: {JobPostId}", JobPostId);
                    ResponseMessage = "Job post not found.";
                    return;
                }

                var userId = await _identityService.GetUserIdAsync();
                if (userId == null)
                {
                    _logger.LogWarning("User not authenticated for JobPostId: {JobPostId}", JobPostId);
                    ResponseMessage = "User not authenticated.";
                    return;
                }

                var usrSettings = await _userSettings.GetUserSettingAsync(userId);
                if (usrSettings == null)
                {
                    _logger.LogWarning("User settings not found for UserId: {UserId}", userId);
                    ResponseMessage = "User settings not found.";
                    return;
                }

                IsGuidedTutorModeEnabled = usrSettings.UseTutorMode;

                CompanyName = jobPost.Company ?? string.Empty;
                JobTitle = jobPost.Title ?? string.Empty;

                JobDescription = jobPost.Description ?? "No job description provided. Interview not available.";

                IsJobDescriptionAvailable = !string.IsNullOrEmpty(jobPost.Description);
                if (!IsJobDescriptionAvailable) 
                {
                    _logger.LogWarning("Job post has no description for JobPostId: {JobPostId}", JobPostId);
                    return;
                }

                var response = await _llmInterviewService.GetInterviewerAnalysisAsync(
                    new UserJobApplicantDTO
                    {
                        JobDescription = JobDescription,
                        UserAnswer = string.Empty,
                        QuestionTopic = string.Empty,
                        History = History,
                        IsInterviewCompleted = false,
                        WeakAreas = WeakAreas,
                        CoveredTopics = CoveredTopics,
                        UserId = await _identityService.GetUserIdAsync()
                    }, InterviewPrompt);

                if (response?.AgentQuestion == null)
                {
                    _logger.LogError("LLM response missing AgentQuestion for JobPostId: {JobPostId}", JobPostId);
                    throw new InvalidOperationException("LLM response missing AgentQuestion");
                }

                InterviewAgentQuestion = response.AgentQuestion;
                QuestionTopic = response.QuestionTopic;
                CoveredTopics = response.CoveredTopics;

                _logger.LogInformation("Interview initialized for JobPostId: {JobPostId}, Company: {CompanyName}, Title: {JobTitle}",
                    JobPostId, CompanyName, JobTitle);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error initializing interview for JobPostId: {JobPostId}", JobPostId);
                ResponseMessage = "An error occurred while loading the job post. Please try again.";
            }
            finally
            {
                OnRequestUIUpdate?.Invoke();
                IsProcessing = false;
            }
        }

        public void Reset()
        {
            History = new();
            CoveredTopics = new();
            WeakAreas = new();
            Evaluations = new();
            QuestionCount = 0;
            InterviewAgentQuestion = string.Empty;
            ResponseMessage = string.Empty;
            IsProcessing = false;
            IsJobDescriptionAvailable = false;
            JobDescription = string.Empty;

            _logger.LogInformation("Interview state reset for JobPostId: {JobPostId}", JobPostId);
        }

        #endregion Component Initialization
    }
}
