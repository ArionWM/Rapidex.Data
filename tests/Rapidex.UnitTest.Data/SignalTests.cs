using Rapidex.Data.Exceptions;
using Rapidex.UnitTest.Data.TestContent;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Rapidex.UnitTest.Data.MessageHub;
public class SignalTests : DbDependedTestsBase<DbSqlServerProvider>
{
    const int HandlerDelayMs = 80;
    public SignalTests(EachTestClassIsolatedFixtureFactory<DbWithProviderFixture<DbSqlServerProvider>> factory) : base(factory)
    {
    }

    [Fact]
    public void T00_Definitions_BlockingSignalsAreSynchronous()
    {
        this.AssertDefinition(DataReleatedSignalConstants.SIGNAL_NEW, isSynchronous: true);
        this.AssertDefinition(DataReleatedSignalConstants.SIGNAL_BEFORESAVE, isSynchronous: true);
        this.AssertDefinition(DataReleatedSignalConstants.SIGNAL_VALIDATE, isSynchronous: true);
        this.AssertDefinition(DataReleatedSignalConstants.SIGNAL_EXEC_LOGIC, isSynchronous: true);
        this.AssertDefinition(DataReleatedSignalConstants.SIGNAL_BEFOREDELETE, isSynchronous: true);
        this.AssertDefinition(DataReleatedSignalConstants.SIGNAL_AFTERDELETE, isSynchronous: true);
        this.AssertDefinition(DataReleatedSignalConstants.SIGNAL_AFTERSAVE, isSynchronous: false);
        this.AssertDefinition(DataReleatedSignalConstants.SIGNAL_AFTERCOMMIT, isSynchronous: false);
    }

    [Fact]
    public void T01_OnNew()
    {
        //ConcreteEntity01
        var db = Database.Dbs.AddMainDbIfNotExists();
        db.Metadata.AddIfNotExist<ConcreteEntity01>();
        List<string> subs1Invokes = new List<string>();
        IResult<int> subs1Result = Rapidex.Signal.Hub.Subscribe("+/+/+/New/ConcreteEntity01", args =>
        {
            IEntityReleatedMessageArguments eargs = (IEntityReleatedMessageArguments)args;
            ConcreteEntity01 cent = (ConcreteEntity01)eargs.Entity;
            cent.Name = RandomHelper.RandomText(10);
            subs1Invokes.Add(cent.Name);
            return args.CreateResult();
        });
        Assert.True(subs1Result.Success);
        try
        {
            using var work = db.BeginWork();
            ConcreteEntity01 ent01 = work.New<ConcreteEntity01>();
            Assert.NotEmpty(subs1Invokes);
            string name01 = subs1Invokes.First();
            Assert.Equal(name01, ent01.Name);
        }
        finally
        {
            Rapidex.Signal.Hub.Unsubscribe(subs1Result.Content);
        }
    }

    [Fact]
    public void T01_BeforeAfterSaveAfterCommit()
    {
        //ConcreteEntity01
        var db = Database.Dbs.AddMainDbIfNotExists();
        db.Metadata.AddIfNotExist<ConcreteEntity01>();
        List<int> handles = new List<int>();
        List<string> beforeSaveInvokes = new List<string>();
        List<string> afterSaveInvokes = new List<string>();
        List<string> afterCommitInvokes = new List<string>();
        try
        {
            IResult<int> subsBeforeSaveResult = Rapidex.Signal.Hub.Subscribe("+/+/+/BeforeSave/ConcreteEntity01", args =>
            {
                IEntityReleatedMessageArguments eargs = (IEntityReleatedMessageArguments)args;
                ConcreteEntity01 cent = (ConcreteEntity01)eargs.Entity;
                cent.Name = RandomHelper.RandomText(10);
                beforeSaveInvokes.Add(cent.Name);
                return args.CreateResult();
            });
            Assert.True(subsBeforeSaveResult.Success);
            handles.Add(subsBeforeSaveResult.Content);
            IResult<int> subsAfterSaveResult = Rapidex.Signal.Hub.Subscribe("+/+/+/AfterSave/ConcreteEntity01", args =>
            {
                IEntityReleatedMessageArguments eargs = (IEntityReleatedMessageArguments)args;
                ConcreteEntity01 cent = (ConcreteEntity01)eargs.Entity;
                cent.Address = RandomHelper.RandomText(10);
                afterSaveInvokes.Add(cent.Address);
                return args.CreateResult();
            });
            Assert.True(subsAfterSaveResult.Success);
            handles.Add(subsAfterSaveResult.Content);
            IResult<int> subsAfterCommitResult = Rapidex.Signal.Hub.Subscribe("+/+/+/AfterCommit/ConcreteEntity01", args =>
            {
                IEntityReleatedMessageArguments eargs = (IEntityReleatedMessageArguments)args;
                ConcreteEntity01 cent = (ConcreteEntity01)eargs.Entity;
                cent.Phone = RandomHelper.RandomText(10);
                afterCommitInvokes.Add(cent.Phone);
                return args.CreateResult();
            });
            Assert.True(subsAfterCommitResult.Success);
            handles.Add(subsAfterCommitResult.Content);
            using var work = db.BeginWork();
            ConcreteEntity01 ent01 = work.New<ConcreteEntity01>();
            work.Save(ent01);
            work.CommitChanges();
            Assert.NotEmpty(beforeSaveInvokes);
            SignalTests.WaitUntil(() => afterSaveInvokes.Count > 0, "AfterSave eşzamansız işlenmedi");
            SignalTests.WaitUntil(() => afterCommitInvokes.Count > 0, "AfterCommit eşzamansız işlenmedi");
        }
        finally
        {
            foreach (var handle in handles)
            {
                Rapidex.Signal.Hub.Unsubscribe(handle);
            }
        }
    }

    [Fact]
    public void T02_OnNew_WaitsForDelayedHandlerAndPersistsValue()
    {
        var db = Database.Dbs.AddMainDbIfNotExists();
        db.Metadata.AddIfNotExist<ConcreteEntity01>();
        db.Structure.ApplyEntityStructure<ConcreteEntity01>();
        string assignedName = RandomHelper.RandomText(10);
        bool handlerCompleted = false;
        IResult<int> subscribeResult = Rapidex.Signal.Hub.Subscribe("+/+/+/New/ConcreteEntity01", async args =>
        {
            await Task.Delay(SignalTests.HandlerDelayMs);
            IEntityReleatedMessageArguments eargs = (IEntityReleatedMessageArguments)args;
            ConcreteEntity01 cent = (ConcreteEntity01)eargs.Entity;
            cent.Name = assignedName;
            handlerCompleted = true;
            return args.CreateResult();
        });
        Assert.True(subscribeResult.Success);
        try
        {
            long id;
            using (var work = db.BeginWork())
            {
                ConcreteEntity01 ent01 = work.New<ConcreteEntity01>();
                Assert.True(handlerCompleted);
                Assert.Equal(assignedName, ent01.Name);
                work.Save(ent01);
                work.CommitChanges();
                id = ent01.Id;
            }
            ConcreteEntity01 loaded = db.Find<ConcreteEntity01>(id).Result;
            loaded.NotNull();
            Assert.Equal(assignedName, loaded.Name);
        }
        finally
        {
            Rapidex.Signal.Hub.Unsubscribe(subscribeResult.Content);
        }
    }

    [Fact]
    public void T03_BeforeSave_WaitsForDelayedHandlerAndPersistsValue()
    {
        var db = Database.Dbs.AddMainDbIfNotExists();
        db.Metadata.AddIfNotExist<ConcreteEntity01>();
        db.Structure.ApplyEntityStructure<ConcreteEntity01>();
        string assignedName = RandomHelper.RandomText(10);
        bool handlerCompleted = false;
        IResult<int> subscribeResult = Rapidex.Signal.Hub.Subscribe("+/+/+/BeforeSave/ConcreteEntity01", async args =>
        {
            await Task.Delay(SignalTests.HandlerDelayMs);
            IEntityReleatedMessageArguments eargs = (IEntityReleatedMessageArguments)args;
            ConcreteEntity01 cent = (ConcreteEntity01)eargs.Entity;
            cent.Name = assignedName;
            handlerCompleted = true;
            return args.CreateResult();
        });
        Assert.True(subscribeResult.Success);
        try
        {
            long id;
            using (var work = db.BeginWork())
            {
                ConcreteEntity01 ent01 = work.New<ConcreteEntity01>();
                work.Save(ent01);
                Assert.True(handlerCompleted);
                Assert.Equal(assignedName, ent01.Name);
                work.CommitChanges();
                id = ent01.Id;
            }
            ConcreteEntity01 loaded = db.Find<ConcreteEntity01>(id).Result;
            loaded.NotNull();
            Assert.Equal(assignedName, loaded.Name);
        }
        finally
        {
            Rapidex.Signal.Hub.Unsubscribe(subscribeResult.Content);
        }
    }

    [Fact]
    public void T04_Validate_WaitsForDelayedHandlerAndBlocksSave()
    {
        var db = Database.Dbs.AddMainDbIfNotExists();
        db.Metadata.AddIfNotExist<ConcreteEntity01>();
        bool handlerCompleted = false;
        IResult<int> subscribeResult = Rapidex.Signal.Hub.Subscribe("+/+/+/Validate/ConcreteEntity01", async args =>
        {
            await Task.Delay(SignalTests.HandlerDelayMs);
            IEntityReleatedMessageArguments eargs = (IEntityReleatedMessageArguments)args;
            ConcreteEntity01 cent = (ConcreteEntity01)eargs.Entity;
            ValidationResult validationResult = new ValidationResult();
            validationResult.Error(nameof(ConcreteEntity01.Name), "Name is required");
            handlerCompleted = true;
            return eargs.CreateHandlingValidationResult(cent, validationResult);
        });
        Assert.True(subscribeResult.Success);
        try
        {
            using var work = db.BeginWork();
            ConcreteEntity01 ent01 = work.New<ConcreteEntity01>();
            ent01.Name = "ValidateTarget";
            DataValidationException exception = Assert.Throws<DataValidationException>(() => work.Save(ent01));
            Assert.True(handlerCompleted);
            Assert.False(exception.ValidationResult.Success);
            IValidationResult validateResult = ent01.Validate().Result;
            Assert.False(validateResult.Success);
        }
        finally
        {
            Rapidex.Signal.Hub.Unsubscribe(subscribeResult.Content);
        }
    }

    [Fact]
    public void T05_ExecLogic_WaitsForDelayedHandler()
    {
        var db = Database.Dbs.AddMainDbIfNotExists();
        db.Metadata.AddIfNotExist<ConcreteEntity01>();
        string assignedName = RandomHelper.RandomText(10);
        bool handlerCompleted = false;
        IResult<int> subscribeResult = Rapidex.Signal.Hub.Subscribe("+/+/+/ExecLogic/ConcreteEntity01", async args =>
        {
            await Task.Delay(SignalTests.HandlerDelayMs);
            IEntityReleatedMessageArguments eargs = (IEntityReleatedMessageArguments)args;
            ConcreteEntity01 cent = (ConcreteEntity01)eargs.Entity;
            cent.Name = assignedName;
            handlerCompleted = true;
            return args.CreateResult();
        });
        Assert.True(subscribeResult.Success);
        try
        {
            using var work = db.BeginWork();
            ConcreteEntity01 ent01 = work.New<ConcreteEntity01>();
            IEntity result = ent01.ExecLogic().Result;
            Assert.True(handlerCompleted);
            Assert.Equal(assignedName, ent01.Name);
            Assert.Equal(assignedName, ((ConcreteEntity01)result).Name);
        }
        finally
        {
            Rapidex.Signal.Hub.Unsubscribe(subscribeResult.Content);
        }
    }

    [Fact]
    public void T06_BeforeDelete_WaitsForDelayedHandler()
    {
        var db = Database.Dbs.AddMainDbIfNotExists();
        db.Metadata.AddIfNotExist<ConcreteEntity01>();
        db.Structure.ApplyEntityStructure<ConcreteEntity01>();
        long id;
        using (var work = db.BeginWork())
        {
            ConcreteEntity01 created = work.New<ConcreteEntity01>();
            created.Name = "DeleteTarget";
            work.Save(created);
            work.CommitChanges();
            id = created.Id;
        }
        bool handlerCompleted = false;
        IResult<int> subscribeResult = Rapidex.Signal.Hub.Subscribe("+/+/+/BeforeDelete/ConcreteEntity01", async args =>
        {
            await Task.Delay(SignalTests.HandlerDelayMs);
            handlerCompleted = true;
            return args.CreateResult();
        });
        Assert.True(subscribeResult.Success);
        try
        {
            ConcreteEntity01 loaded = db.Find<ConcreteEntity01>(id).Result;
            loaded.NotNull();
            using var work = db.BeginWork();
            work.Delete(loaded);
            Assert.True(handlerCompleted);
            work.CommitChanges();
        }
        finally
        {
            Rapidex.Signal.Hub.Unsubscribe(subscribeResult.Content);
        }
    }

    /// <summary>
    /// Kayıtlı sinyal tanımının entity ilişkisi ve eşzaman bayrağını doğrular.
    /// </summary>
    /// <param name="signalName">Sinyal adı</param>
    /// <param name="isSynchronous">Beklenen eşzaman değeri</param>
    protected void AssertDefinition(string signalName, bool isSynchronous)
    {
        ISignalDefinition definition = Rapidex.Signal.Hub.Definitions.Find(signalName);
        definition.NotNull($"Signal definition not found: {signalName}");
        Assert.True(definition.IsEntityReleated);
        Assert.Equal(isSynchronous, definition.IsSynchronous);
    }

    /// <summary>
    /// Koşul gerçekleşene veya süre dolana kadar bekler.
    /// </summary>
    /// <param name="condition">Beklenen koşul</param>
    /// <param name="timeoutMessage">Süre dolunca yazılacak ileti</param>
    /// <param name="timeoutMs">En çok beklenecek milisaniye</param>
    protected static void WaitUntil(Func<bool> condition, string timeoutMessage, int timeoutMs = 2000)
    {
        condition.NotNull();
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            if (DateTimeOffset.UtcNow > deadline)
                Assert.Fail(timeoutMessage);
            Thread.Sleep(20);
        }
    }
}
