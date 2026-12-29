// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using System.Diagnostics;

namespace CogTests
{
    /// <summary>
    /// Base class for the command line tests. Each test class overrides Execute() and uses the
    /// Check helpers. Call Run() to execute it and print PASS / FAIL / SKIP lines to the console.
    /// </summary>
    public abstract class TestBase
    {
        private Int32 _passed;
        private Int32 _failed;

        /// <summary>Name shown in the console output. Defaults to the class name.</summary>
        public virtual String Name => GetType().Name;

        /// <summary>The test body.</summary>
        protected abstract void Execute();

        /// <summary>Runs the test and returns true when nothing failed (a skipped test counts as passed).</summary>
        public Boolean Run()
        {
            _passed = 0;
            _failed = 0;

            Console.WriteLine();
            Console.WriteLine("========================================");
            Console.WriteLine($"TEST: {Name}");
            Console.WriteLine("========================================");

            Stopwatch stopwatch = Stopwatch.StartNew();

            try
            {
                Execute();
            }
            catch (SkipTestException skip)
            {
                Console.WriteLine($"  SKIP  {skip.Message}");
            }
            catch (Exception exception)
            {
                _failed++;
                Console.WriteLine($"  FAIL  Unexpected exception: {exception.GetType().Name}: {exception.Message}");
            }

            stopwatch.Stop();

            String result = _failed == 0 ? "PASSED" : "FAILED";
            Console.WriteLine($"  {result}: {_passed} passed, {_failed} failed ({stopwatch.ElapsedMilliseconds} ms)");

            return _failed == 0;
        }

        /// <summary>Records a passed or failed check.</summary>
        protected void Check(Boolean condition, String description)
        {
            if (condition)
            {
                _passed++;
                Console.WriteLine($"  PASS  {description}");
            }
            else
            {
                _failed++;
                Console.WriteLine($"  FAIL  {description}");
            }
        }

        /// <summary>Checks that two values are equal.</summary>
        protected void CheckEqual<T>(T expected, T actual, String description)
        {
            Boolean equal = EqualityComparer<T>.Default.Equals(expected, actual);
            Check(equal, equal ? description : $"{description} (expected \"{expected}\", got \"{actual}\")");
        }

        /// <summary>Checks that an action throws an exception type.</summary>
        protected void CheckThrows<TException>(Action action, String description) where TException : Exception
        {
            try
            {
                action();
                Check(false, $"{description} (no exception thrown)");
            }
            catch (TException)
            {
                Check(true, description);
            }
            catch (Exception exception)
            {
                Check(false, $"{description} (threw {exception.GetType().Name} instead of {typeof(TException).Name})");
            }
        }

        /// <summary>Prints an INFO line.</summary>
        protected static void Info(String text)
        {
            Console.WriteLine($"  INFO  {text}");
        }

        /// <summary>Stops the test and reports it as skipped.</summary>
        protected static void Skip(String reason)
        {
            throw new SkipTestException(reason);
        }

        /// <summary>Returns an environment variable, or skips the test when it is not set.</summary>
        protected static String RequireEnvironment(String name, String purpose)
        {
            String? value = Environment.GetEnvironmentVariable(name);

            if (String.IsNullOrWhiteSpace(value))
            {
                Skip($"Set the {name} environment variable to {purpose}.");
            }

            return value!;
        }

        /// <summary>Thrown to skip the rest of a test.</summary>
        private sealed class SkipTestException : Exception
        {
            /// <summary>Creates the exception.</summary>
            public SkipTestException(String message) : base(message)
            {
            }
        }
    }
}
