using System.Collections.Generic;
using NUnit.Framework;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.Save;

public class GameContextRestoreTests
{
    private GameContext _context;

    [SetUp]
    public void SetUp()
    {
        _context = new GameContext(null, null, null);
    }

    [Test]
    public void RestoreStoryVariables_ValidData_RestoresAllVariables()
    {
        var variables = new List<StoryVariableSaveData>
        {
            new StoryVariableSaveData { Key = "Trust", Value = 10 },
            new StoryVariableSaveData { Key = "Chapter", Value = 2 },
            new StoryVariableSaveData { Key = "Debt", Value = -5 },
            new StoryVariableSaveData { Key = "Unlocked", Value = 0 }
        };

        bool result = _context.RestoreStoryVariables(variables);

        Assert.IsTrue(result);
        Assert.AreEqual(4, _context.StoryVariables.Count);
        Assert.AreEqual(10, _context.StoryVariables["Trust"]);
        Assert.AreEqual(2, _context.StoryVariables["Chapter"]);
        Assert.AreEqual(-5, _context.StoryVariables["Debt"]);
        Assert.AreEqual(0, _context.StoryVariables["Unlocked"]);
    }

    [Test]
    public void RestoreStoryVariables_EmptyList_ClearsExistingVariables()
    {
        _context.SetStoryVariable("Trust", 10);

        bool result = _context.RestoreStoryVariables(
            new List<StoryVariableSaveData>());

        Assert.IsTrue(result);
        Assert.AreEqual(0, _context.StoryVariables.Count);
    }

    [Test]
    public void RestoreStoryVariables_NullList_ReturnsFalseAndKeepsOldData()
    {
        _context.SetStoryVariable("Trust", 10);

        bool result = _context.RestoreStoryVariables(null);

        Assert.IsFalse(result);
        Assert.AreEqual(1, _context.StoryVariables.Count);
        Assert.AreEqual(10, _context.StoryVariables["Trust"]);
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("   ")]
    public void RestoreStoryVariables_InvalidKey_ReturnsFalseAndKeepsOldData(
        string invalidKey)
    {
        _context.SetStoryVariable("Trust", 10);

        var variables = new List<StoryVariableSaveData>
        {
            new StoryVariableSaveData { Key = "Chapter", Value = 2 },
            new StoryVariableSaveData { Key = invalidKey, Value = 5 }
        };

        bool result = _context.RestoreStoryVariables(variables);

        Assert.IsFalse(result);
        Assert.AreEqual(1, _context.StoryVariables.Count);
        Assert.AreEqual(10, _context.StoryVariables["Trust"]);
        Assert.IsFalse(_context.StoryVariables.ContainsKey("Chapter"));
    }

    [Test]
    public void RestoreStoryVariables_DuplicateKey_ReturnsFalseAndKeepsOldData()
    {
        _context.SetStoryVariable("Trust", 10);

        var variables = new List<StoryVariableSaveData>
        {
            new StoryVariableSaveData { Key = "Chapter", Value = 2 },
            new StoryVariableSaveData { Key = "Chapter", Value = 3 }
        };

        bool result = _context.RestoreStoryVariables(variables);

        Assert.IsFalse(result);
        Assert.AreEqual(1, _context.StoryVariables.Count);
        Assert.AreEqual(10, _context.StoryVariables["Trust"]);
        Assert.IsFalse(_context.StoryVariables.ContainsKey("Chapter"));
    }
    [Test]
    public void TryPrepareRestore_DoesNotModifyCurrentVariables()
    {
        _context.SetStoryVariable("Trust", 10);

        var variables = new List<StoryVariableSaveData>
    {
        new StoryVariableSaveData
        {
            Key = "Trust",
            Value = 50
        },
        new StoryVariableSaveData
        {
            Key = "Chapter",
            Value = 3
        }
    };

        bool result = _context.TryPrepareRestoreStoryVariables(
            variables,
            out GameContext.PreparedRestoreState prepared,
            out string error);

        Assert.IsTrue(result, error);
        Assert.IsNotNull(prepared);

        Assert.AreEqual(10, _context.StoryVariables["Trust"]);
        Assert.IsFalse(_context.StoryVariables.ContainsKey("Chapter"));
    }

    [Test]
    public void ApplyPreparedRestore_ReplacesVariablesAndCannotApplyTwice()
    {
        _context.SetStoryVariable("Trust", 10);

        var variables = new List<StoryVariableSaveData>
    {
        new StoryVariableSaveData
        {
            Key = "Trust",
            Value = 50
        },
        new StoryVariableSaveData
        {
            Key = "Chapter",
            Value = 3
        }
    };

        Assert.IsTrue(_context.TryPrepareRestoreStoryVariables(
            variables,
            out GameContext.PreparedRestoreState prepared,
            out string error), error);

        Assert.IsTrue(_context.ApplyPreparedRestore(prepared));

        Assert.AreEqual(50, _context.StoryVariables["Trust"]);
        Assert.AreEqual(3, _context.StoryVariables["Chapter"]);

        Assert.IsFalse(_context.ApplyPreparedRestore(prepared));
    }
}