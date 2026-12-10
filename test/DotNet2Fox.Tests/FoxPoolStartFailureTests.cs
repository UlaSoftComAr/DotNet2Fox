using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading.Tasks;

namespace DotNet2Fox.Tests
{
    /// <summary>
    /// A failed start must release the pool slot; otherwise, once all slots
    /// are lost, GetObject() waits forever.
    /// </summary>
    [TestClass()]
    public class FoxPoolStartFailureTests
    {
        private const int MaxWaitMilliseconds = 60000;
        private const string Key = "StartFailure";

        [TestMethod()]
        public void PoolGetObjectStartFailureReleasesSlotTest()
        {
            RunWithFailingApp(() => Task.Run(() => FoxPool.GetObject(Key)));
        }

        [TestMethod()]
        public void PoolGetObjectAsyncStartFailureReleasesSlotTest()
        {
            RunWithFailingApp(() => FoxPool.GetObjectAsync(Key));
        }

        private static void RunWithFailingApp(Func<Task<Fox>> getObject)
        {
            int poolSize = FoxPool.PoolSize;
            try
            {
                FoxPool.ClearPool();
                FoxPool.DebugMode = false;
                FoxPool.PoolSize = 1;
                FoxPool.SetFoxAppType<FailingFoxApp>();
                // With PoolSize = 1, the second request hangs if the first
                // one leaked its slot.
                for (int i = 0; i < 2; i++)
                {
                    AssertFails(getObject());
                    Assert.AreEqual(0, FoxPool.instanceCount);
                }
            }
            finally
            {
                FoxPool.ResetFoxAppType();
                FoxPool.PoolSize = poolSize;
                FoxPool.ClearPool();
            }
        }

        private static void AssertFails(Task<Fox> task)
        {
            bool finished = ((IAsyncResult)task).AsyncWaitHandle
                .WaitOne(MaxWaitMilliseconds);
            Assert.IsTrue(finished, "GetObject() did not return");
            Assert.IsTrue(task.IsFaulted);
            Assert.IsInstanceOfType(task.Exception.GetBaseException()
                , typeof(InvalidOperationException));
        }

        private class FailingFoxApp : IFoxApp
        {
            public void EndApp(Fox fox, string key, bool debugMode) { }

            public void EndRequest(Fox fox, string key, bool debugMode) { }

            public void StartApp(Fox fox, string key, bool debugMode)
                => throw new InvalidOperationException("StartApp failed");

            public Task StartAppAsync(Fox fox, string key, bool debugMode)
                => throw new InvalidOperationException("StartApp failed");

            public void StartRequest(Fox fox, string key, bool debugMode) { }

            public Task StartRequestAsync(Fox fox, string key, bool debugMode)
                => Task.CompletedTask;
        }
    }
}