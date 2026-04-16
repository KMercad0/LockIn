namespace LockIn.Helpers;

using System.Collections.Generic;
using LockIn.Models;

public static class QuizSeed
{
    public static IReadOnlyList<QuizQuestion> Default { get; } = new List<QuizQuestion>
    {
        new() { Question = "What's 9 + 10?", Options = new() { "sbeve", "steve", "21", "69 - 68 + 1" }, CorrectIndex = 2 },
        new() { Question = "How many holes in a polo?", Options = new() { "1", "2", "3", "4" }, CorrectIndex = 3 },
        new() { Question = "How many times can you subtract 5 from 25?", Options = new() { "5", "1", "25", "Infinity" }, CorrectIndex = 1 },
        new() { Question = "If you're in a race and pass the person in 2nd, what place are you in?", Options = new() { "1st", "2nd", "3rd", "Depends on the vibe" }, CorrectIndex = 1 },
        new() { Question = "A plane crashes on the border of US and Canada. Where do you bury the survivors?", Options = new() { "US", "Canada", "You don't bury survivors", "Both" }, CorrectIndex = 2 },
        new() { Question = "How many months have 28 days?", Options = new() { "1", "2", "12", "None" }, CorrectIndex = 2 },
        new() { Question = "What can you put in a bucket to make it lighter?", Options = new() { "Ice", "Air", "A hole", "Feathers" }, CorrectIndex = 2 },
        new() { Question = "\"Road work ahead?\" What's the correct response?", Options = new() { "That's dangerous", "Call 911", "\"Uh yeah, I sure hope it does\"", "Turn around" }, CorrectIndex = 2 },
        new() { Question = "What day is it, my dudes?", Options = new() { "Monday", "Friday", "Wednesday", "Everyday" }, CorrectIndex = 2 },
        new() { Question = "\"I could have dropped my ___!\"", Options = new() { "Phone", "Baby", "Sandwich", "Croissant" }, CorrectIndex = 3 },
        new() { Question = "\"Somebody once told me the world is gonna ___\"", Options = new() { "end", "explode", "roll me", "be flat" }, CorrectIndex = 2 },
        new() { Question = "What does \"F\" in chat mean?", Options = new() { "Fail", "Fun", "Pay respects", "Forfeit" }, CorrectIndex = 2 },
        new() { Question = "How many seconds was a Vine video?", Options = new() { "3", "6", "10", "15" }, CorrectIndex = 1 },
        new() { Question = "\"Never gonna give you ___\"", Options = new() { "away", "out", "up", "in" }, CorrectIndex = 2 },
        new() { Question = "What is 0.1 + 0.2 in most programming languages?", Options = new() { "0.3", "0.30000000000000004", "Error", "NaN" }, CorrectIndex = 1 },
        new() { Question = "What should you be doing right now?", Options = new() { "Playing games", "Scrolling TikTok", "Checking Discord", "Locking in" }, CorrectIndex = 3 },
    };
}
