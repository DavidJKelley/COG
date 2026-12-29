-- Unless explicitly acquired and licensed from Licensor under another license, the contents of this file are
-- subject to the Reciprocal Public License ("RPL") Version 1.5, or subsequent versions as allowed by the RPL,
-- and You may not copy or use this file in either source code or executable form, except in compliance with the
-- terms and conditions of the RPL.
--
-- All software distributed under the RPL is provided strictly on an "AS IS" basis, WITHOUT WARRANTY OF ANY KIND,
-- EITHER EXPRESS OR IMPLIED, AND LICENSOR HEREBY DISCLAIMS ALL SUCH WARRANTIES, INCLUDING WITHOUT LIMITATION,
-- ANY WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE, QUIET ENJOYMENT, OR NON-INFRINGEMENT. See
-- the RPL for specific language governing rights and limitations under the RPL.

-- =====================================================================================
-- cog_chain.sql
-- COG, a blockchain of server and software resources (CogChain library, CogApi service).
--
-- Used when a COG node keeps its chain in PostgreSQL (CogApi with Cog:Store = Postgres); with the default file
-- store these tables stay empty. The chain is the source of truth: each node rebuilds the state (accounts, resources,
-- grants, leases) by replaying the blocks, so only the blocks are stored. cog.chain_transaction repeats each transaction's
-- header and payload so the chain can be searched with SQL; it is written in the same database transaction as its block.
--
--   cog.block              one row per block: header columns and the whole block as JSON (data).
--   cog.chain_transaction  one row per transaction: id, block, position, type, sender, nonce, signing time, payload.
--   cog.resource_event     (view) every resource transaction in chain order, with the resource id from the payload.
-- =====================================================================================

CREATE SCHEMA IF NOT EXISTS cog;

CREATE TABLE cog.block (
    block_index         bigint PRIMARY KEY CHECK (block_index >= 0),
    hash                text NOT NULL UNIQUE CHECK (length(hash) = 64),
    previous_hash       text NOT NULL CHECK (length(previous_hash) = 64),
    sealed_utc          timestamptz NOT NULL,
    validator           text NOT NULL,          -- empty for genesis
    merkle_root         text NOT NULL,
    transaction_count   integer NOT NULL CHECK (transaction_count >= 0),
    data                jsonb NOT NULL,
    stored_utc          timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX block_validator_idx ON cog.block (validator);

CREATE TABLE cog.chain_transaction (
    transaction_id      text PRIMARY KEY CHECK (length(transaction_id) = 64),
    block_index         bigint NOT NULL REFERENCES cog.block (block_index) ON DELETE CASCADE,
    position            integer NOT NULL CHECK (position >= 0),
    type                text NOT NULL,
    sender              text NOT NULL,
    nonce               bigint NOT NULL CHECK (nonce >= 1),
    signed_utc          timestamptz NOT NULL,
    payload             jsonb NOT NULL,
    UNIQUE (block_index, position),
    UNIQUE (sender, nonce)
);

CREATE INDEX chain_transaction_type_idx ON cog.chain_transaction (type);
CREATE INDEX chain_transaction_resource_idx ON cog.chain_transaction ((payload ->> 'resourceId')) WHERE payload ? 'resourceId';

CREATE VIEW cog.resource_event AS
SELECT t.payload ->> 'resourceId' AS resource_id,
       t.type,
       t.sender,
       b.block_index,
       b.sealed_utc,
       t.transaction_id,
       t.payload
FROM cog.chain_transaction t
JOIN cog.block b ON b.block_index = t.block_index
WHERE t.payload ? 'resourceId'
ORDER BY b.block_index, t.position;
