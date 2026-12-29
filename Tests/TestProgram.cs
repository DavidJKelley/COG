// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

namespace CogTests
{
    /// <summary>Runs the test classes: all of them, or the ones named on the command line. Exit code 1 when one failed.</summary>
    public static class TestProgram
    {
        /// <summary>The entry point.</summary>
        public static Int32 Main(String[] args)
        {
            List<Type> classes = typeof(TestProgram).Assembly.GetTypes()
                .Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(TestBase)))
                .OrderBy(type => type.Name, StringComparer.Ordinal).ToList();
            String? unknown = args.FirstOrDefault(name => classes.All(type => !type.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));
            if (unknown != null)
            {
                Console.Error.WriteLine("No test class " + unknown + ". There are: " + String.Join(", ", classes.Select(type => type.Name)));
                return 2;
            }
            List<String> failed = new List<String>();
            foreach (Type type in classes.Where(type => args.Length == 0 || args.Contains(type.Name, StringComparer.OrdinalIgnoreCase)))
            {
                if (!((TestBase)Activator.CreateInstance(type)!).Run())
                {
                    failed.Add(type.Name);
                }
            }
            Console.WriteLine();
            Console.WriteLine(failed.Count == 0 ? "All test classes passed." : "FAILED: " + String.Join(", ", failed));
            return failed.Count == 0 ? 0 : 1;
        }
    }
}
