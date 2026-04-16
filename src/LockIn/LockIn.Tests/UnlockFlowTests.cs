namespace LockIn.Tests;

using System;
using System.Collections.Generic;
using LockIn.Helpers;
using LockIn.Models;
using LockIn.ViewModels;

public class UnlockFlowTests
{
    private static LockedApp NewApp(string name = "TestApp") => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        ExecutablePath = @"C:\tmp\test.exe",
        ProcessName = "test",
        IsLocked = true,
        LockMode = "manual",
    };

    private static List<QuizQuestion> BuildPool(int count = 4)
    {
        var list = new List<QuizQuestion>();
        for (var i = 0; i < count; i++)
        {
            list.Add(new QuizQuestion
            {
                Question = $"Q{i}",
                Options = new List<string> { "a", "b", "c", "d" },
                CorrectIndex = i % 4,
            });
        }
        return list;
    }

    // ---------- Level 1 ----------

    [Fact]
    public void Level1_YesThreeTimes_FiresLevelCompletedOnce()
    {
        var vm = new Level1ViewModel("Steam");
        var completions = 0;
        vm.LevelCompleted += (_, _) => completions++;

        vm.YesCommand.Execute(null);
        vm.YesCommand.Execute(null);
        vm.YesCommand.Execute(null);

        Assert.Equal(1, completions);
    }

    [Fact]
    public void Level1_NoOnAnyPrompt_FiresAbortRequested_AndNoCompletion()
    {
        var vm = new Level1ViewModel("Steam");
        var aborts = 0;
        var completions = 0;
        vm.AbortRequested += (_, _) => aborts++;
        vm.LevelCompleted += (_, _) => completions++;

        vm.YesCommand.Execute(null);
        vm.YesCommand.Execute(null);
        vm.NoCommand.Execute(null);

        Assert.Equal(1, aborts);
        Assert.Equal(0, completions);
    }

    [Fact]
    public void Level1_PromptTextUsesAppNameAtEachIndex()
    {
        var vm = new Level1ViewModel("Discord");

        Assert.Equal("Do you want to unlock 'Discord'?", vm.PromptText);
        vm.YesCommand.Execute(null);
        Assert.Equal("Do you REALLY want to unlock 'Discord'?", vm.PromptText);
        vm.YesCommand.Execute(null);
        Assert.Equal("Do you REALLY REALLY REALLY want to unlock 'Discord'?", vm.PromptText);
    }

    // ---------- Level 2 ----------

    [Fact]
    public void Level2_WrongInput_StaysOnSamePrompt_SetsAttemptError_ClearsInput()
    {
        var vm = new Level2ViewModel("Steam");
        vm.UserInput = "wrong text";

        vm.SubmitCommand.Execute(null);

        Assert.Equal(0, vm.PromptIndex);
        Assert.True(vm.AttemptError);
        Assert.Equal(string.Empty, vm.UserInput);
    }

    [Fact]
    public void Level2_CorrectInputOnAllThree_FiresLevelCompleted()
    {
        var vm = new Level2ViewModel("Steam");
        var completions = 0;
        vm.LevelCompleted += (_, _) => completions++;

        vm.UserInput = "I want to unlock Steam";
        vm.SubmitCommand.Execute(null);
        Assert.Equal(1, vm.PromptIndex);

        vm.UserInput = "I want to unlock Steam pretty please";
        vm.SubmitCommand.Execute(null);
        Assert.Equal(2, vm.PromptIndex);

        vm.UserInput = "I want to unlock Steam because I'm not locking in pretty pretty please uwu";
        vm.SubmitCommand.Execute(null);

        Assert.Equal(1, completions);
    }

    [Fact]
    public void Level2_IsCaseSensitive()
    {
        var vm = new Level2ViewModel("Steam");
        vm.UserInput = "I WANT TO UNLOCK STEAM";

        vm.SubmitCommand.Execute(null);

        Assert.Equal(0, vm.PromptIndex);
        Assert.True(vm.AttemptError);
    }

    [Fact]
    public void Level2_TrimsTrailingWhitespace()
    {
        var vm = new Level2ViewModel("Steam");
        vm.UserInput = "I want to unlock Steam\n";

        vm.SubmitCommand.Execute(null);

        Assert.Equal(1, vm.PromptIndex);
    }

    // ---------- Level 3 ----------

    [Fact]
    public void Level3_CorrectAnswer_FiresLevelCompleted()
    {
        var pool = BuildPool(4);
        var vm = new Level3ViewModel(pool, new Random(42));
        var completions = 0;
        vm.LevelCompleted += (_, _) => completions++;

        vm.SelectedIndex = vm.CurrentQuestion.CorrectIndex;
        vm.SubmitCommand.Execute(null);

        Assert.Equal(1, completions);
    }

    [Fact]
    public void Level3_WrongAnswer_Rerolls_ClearsSelection_NoCompletion()
    {
        var pool = BuildPool(4);
        var vm = new Level3ViewModel(pool, new Random(42));
        var completions = 0;
        vm.LevelCompleted += (_, _) => completions++;
        var originalQuestion = vm.CurrentQuestion;

        var wrongIndex = (vm.CurrentQuestion.CorrectIndex + 1) % 4;
        vm.SelectedIndex = wrongIndex;
        vm.SubmitCommand.Execute(null);

        Assert.NotSame(originalQuestion, vm.CurrentQuestion);
        Assert.Null(vm.SelectedIndex);
        Assert.Equal(0, completions);
        Assert.True(vm.AttemptError);
    }

    [Fact]
    public void Level3_PoolOfOne_WrongAnswer_StaysOnSameQuestion_NoCompletion()
    {
        var pool = BuildPool(1);
        var vm = new Level3ViewModel(pool, new Random(42));
        var completions = 0;
        vm.LevelCompleted += (_, _) => completions++;
        var originalQuestion = vm.CurrentQuestion;

        var wrongIndex = (vm.CurrentQuestion.CorrectIndex + 1) % 4;
        vm.SelectedIndex = wrongIndex;
        vm.SubmitCommand.Execute(null);

        Assert.Same(originalQuestion, vm.CurrentQuestion);
        Assert.Equal(0, completions);
    }

    [Fact]
    public void Level3_EmptyPool_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Level3ViewModel(new List<QuizQuestion>()));
    }

    // ---------- Level 4 ----------

    [Fact]
    public void Level4_Prompt0_WrongInput_StaysAndSetsError()
    {
        var vm = new Level4ViewModel();
        vm.UserInput = "wrongpassword";

        vm.SubmitCommand.Execute(null);

        Assert.Equal(0, vm.PromptIndex);
        Assert.True(vm.AttemptError);
    }

    [Fact]
    public void Level4_Prompt1_Base64_IsCaseSensitive()
    {
        var base64 = HashHelper.ToBase64("unlockmylockin");

        Assert.True(Level4ViewModel.IsCorrect(base64, promptIndex: 1));
        Assert.False(Level4ViewModel.IsCorrect(base64.ToLowerInvariant(), promptIndex: 1));
    }

    [Fact]
    public void Level4_Prompt2_Md5_IsCaseInsensitive()
    {
        var md5 = HashHelper.ToMd5Hex("unlockmylockin");

        Assert.True(Level4ViewModel.IsCorrect(md5, promptIndex: 2));
        Assert.True(Level4ViewModel.IsCorrect(md5.ToUpperInvariant(), promptIndex: 2));
        Assert.True(Level4ViewModel.IsCorrect($"  {md5}  ", promptIndex: 2));
    }

    [Fact]
    public void Level4_Prompt3_FinalPhrase_IsCaseSensitive()
    {
        Assert.True(Level4ViewModel.IsCorrect("im not locked in", promptIndex: 3));
        Assert.False(Level4ViewModel.IsCorrect("IM NOT LOCKED IN", promptIndex: 3));
    }

    [Fact]
    public void Level4_CompletingAllFourPrompts_FiresLevelCompletedOnce()
    {
        var vm = new Level4ViewModel();
        var completions = 0;
        vm.LevelCompleted += (_, _) => completions++;

        vm.UserInput = "unlockmylockin";
        vm.SubmitCommand.Execute(null);
        Assert.Equal(1, vm.PromptIndex);

        vm.UserInput = HashHelper.ToBase64("unlockmylockin");
        vm.SubmitCommand.Execute(null);
        Assert.Equal(2, vm.PromptIndex);

        vm.UserInput = HashHelper.ToMd5Hex("unlockmylockin");
        vm.SubmitCommand.Execute(null);
        Assert.Equal(3, vm.PromptIndex);

        vm.UserInput = "im not locked in";
        vm.SubmitCommand.Execute(null);

        Assert.Equal(1, completions);
    }

    [Fact]
    public void Level4_ShowBase64LinkOnPrompt1_ShowMd5LinkOnPrompt2()
    {
        var vm = new Level4ViewModel();

        Assert.False(vm.ShowBase64Link);
        Assert.False(vm.ShowMd5Link);

        vm.PromptIndex = 1;
        Assert.True(vm.ShowBase64Link);
        Assert.False(vm.ShowMd5Link);

        vm.PromptIndex = 2;
        Assert.False(vm.ShowBase64Link);
        Assert.True(vm.ShowMd5Link);
    }

    // ---------- UnlockViewModel composition ----------

    [Fact]
    public void UnlockVm_CompletingLevel1_AdvancesToLevel2()
    {
        var vm = new UnlockViewModel(NewApp(), BuildPool());

        vm.Level1.YesCommand.Execute(null);
        vm.Level1.YesCommand.Execute(null);
        vm.Level1.YesCommand.Execute(null);

        Assert.Equal(UnlockLevel.Level2, vm.CurrentLevel);
    }

    [Fact]
    public void UnlockVm_CompletingAllFourLevels_FiresUnlockCompleted()
    {
        var pool = BuildPool();
        var vm = new UnlockViewModel(NewApp("TestApp"), pool);
        var completions = 0;
        vm.UnlockCompleted += (_, _) => completions++;

        // Level 1
        vm.Level1.YesCommand.Execute(null);
        vm.Level1.YesCommand.Execute(null);
        vm.Level1.YesCommand.Execute(null);

        // Level 2
        vm.Level2.UserInput = "I want to unlock TestApp";
        vm.Level2.SubmitCommand.Execute(null);
        vm.Level2.UserInput = "I want to unlock TestApp pretty please";
        vm.Level2.SubmitCommand.Execute(null);
        vm.Level2.UserInput = "I want to unlock TestApp because I'm not locking in pretty pretty please uwu";
        vm.Level2.SubmitCommand.Execute(null);

        // Level 3
        vm.Level3.SelectedIndex = vm.Level3.CurrentQuestion.CorrectIndex;
        vm.Level3.SubmitCommand.Execute(null);

        // Level 4
        vm.Level4.UserInput = "unlockmylockin";
        vm.Level4.SubmitCommand.Execute(null);
        vm.Level4.UserInput = HashHelper.ToBase64("unlockmylockin");
        vm.Level4.SubmitCommand.Execute(null);
        vm.Level4.UserInput = HashHelper.ToMd5Hex("unlockmylockin");
        vm.Level4.SubmitCommand.Execute(null);
        vm.Level4.UserInput = "im not locked in";
        vm.Level4.SubmitCommand.Execute(null);

        Assert.Equal(1, completions);
        Assert.Equal(UnlockLevel.Done, vm.CurrentLevel);
    }

    [Fact]
    public void UnlockVm_Level1Abort_ReraisesAbortRequested_NoUnlockCompleted()
    {
        var vm = new UnlockViewModel(NewApp(), BuildPool());
        var aborts = 0;
        var completions = 0;
        vm.AbortRequested += (_, _) => aborts++;
        vm.UnlockCompleted += (_, _) => completions++;

        vm.Level1.NoCommand.Execute(null);

        Assert.Equal(1, aborts);
        Assert.Equal(0, completions);
        Assert.Equal(UnlockLevel.Level1, vm.CurrentLevel);
    }
}
