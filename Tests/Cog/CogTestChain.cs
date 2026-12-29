// Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
// subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
// and You may not copy or use this file in either source code or executable form, except in compliance with the
// terms and conditions of the RPL.
//
// All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
// EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
// ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
// the RPL for specific language governing rights and limitations under the RPL.

using CogChain;
using CogChain.Store;
using CogSdk.Crypto;
using CogSdk.Models;
using CogSdk.Transactions;

namespace CogTests
{
    /// <summary>
    /// A COG ledger without HTTP for the rule tests: one validator, a clock the test moves, and helpers that sign a
    /// transaction with the next nonce, submit it and seal it into a block.
    /// </summary>
    public sealed class CogTestChain : IDisposable
    {
        /// <summary>Creates the chain (genesis at the clock's time) over a store (in memory by default).</summary>
        public CogTestChain(ICogBlockStore? store = null, Boolean openRegistration = true, CogKeyPair? validator = null)
        {
            Store = store ?? new InMemoryCogBlockStore();
            Validator = validator ?? CogKeyPair.Create("validator");
            Options = new CogChainOptions { ChainId = "cog-test", OpenRegistration = openRegistration, BlockIntervalSeconds = 1 };
            Ledger = new CogLedger(Store, Options, clock: () => Now);
            Ledger.InitializeAsync(Validator).GetAwaiter().GetResult();
        }

        /// <summary>The time the ledger and the transactions use.</summary>
        public DateTimeOffset Now { get; set; } = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

        /// <summary>The store.</summary>
        public ICogBlockStore Store { get; }

        /// <summary>The options.</summary>
        public CogChainOptions Options { get; }

        /// <summary>The ledger.</summary>
        public CogLedger Ledger { get; }

        /// <summary>The only validator.</summary>
        public CogKeyPair Validator { get; }

        /// <summary>Signs a transaction with the key and its next nonce.</summary>
        public CogTransaction Build(CogKeyPair key, Func<CogTransactionBuilder, Int64, CogTransaction> build)
        {
            return build(new CogTransactionBuilder(key, () => Now), Ledger.GetNonce(key.Address).Next);
        }

        /// <summary>Submits (no block yet); the result says whether it was accepted.</summary>
        public CogSubmitResult Submit(CogTransaction transaction)
        {
            return Ledger.SubmitAsync(transaction).GetAwaiter().GetResult();
        }

        /// <summary>Signs, submits and seals; returns the error, or empty when it went into a block.</summary>
        public String Send(CogKeyPair key, Func<CogTransactionBuilder, Int64, CogTransaction> build)
        {
            CogSubmitResult result = Submit(Build(key, build));
            if (!result.Accepted)
            {
                return result.Error;
            }
            Seal();
            return String.Empty;
        }

        /// <summary>Seals what is pending, one second after the clock (the clock moves on).</summary>
        public CogBlock? Seal()
        {
            Now = Now.AddSeconds(1);
            return Ledger.SealAsync(Validator).GetAwaiter().GetResult();
        }

        /// <summary>A new key registered by itself.</summary>
        public CogKeyPair Account(String name, String kind = CogAccountKinds.Software)
        {
            CogKeyPair key = CogKeyPair.Create(name);
            String error = Send(key, (builder, nonce) => builder.RegisterSelf(nonce, name, kind));
            if (error.Length > 0)
            {
                throw new InvalidOperationException("Could not register " + name + ": " + error);
            }
            return key;
        }

        /// <summary>Releases the validator key.</summary>
        public void Dispose()
        {
            Validator.Dispose();
        }
    }
}
