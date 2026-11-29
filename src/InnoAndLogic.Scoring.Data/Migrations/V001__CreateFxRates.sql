CREATE TABLE IF NOT EXISTS ${schema}.fx_rates (
    rate_date       date           NOT NULL,
    base_currency   char(3)        NOT NULL CHECK (base_currency ~ '^[A-Z]{3}$'),
    quote_currency  char(3)        NOT NULL CHECK (quote_currency ~ '^[A-Z]{3}$'),
    rate            numeric(20,10) NOT NULL CHECK (rate > 0),
    source          varchar(32)    NOT NULL,
    fetched_at      timestamptz    NOT NULL DEFAULT now(),
    PRIMARY KEY (rate_date, base_currency, quote_currency, source)
);

COMMENT ON TABLE ${schema}.fx_rates IS 'Daily FX rates as published: one unit of base_currency costs rate units of quote_currency. Shared by EDGAR and tsx (InnoAndLogic.Scoring.Data).';
COMMENT ON COLUMN ${schema}.fx_rates.rate_date IS 'The day the source published the rate for.';
COMMENT ON COLUMN ${schema}.fx_rates.base_currency IS 'ISO 4217 code of the currency one unit of which is priced.';
COMMENT ON COLUMN ${schema}.fx_rates.quote_currency IS 'ISO 4217 code of the currency the rate is expressed in.';
COMMENT ON COLUMN ${schema}.fx_rates.rate IS 'Units of quote_currency per one unit of base_currency, as published; never restated.';
COMMENT ON COLUMN ${schema}.fx_rates.source IS 'boc (Bank of Canada Valet, attribution required) or frankfurter-ecb (ECB via Frankfurter v2).';
COMMENT ON COLUMN ${schema}.fx_rates.fetched_at IS 'When the row was first stored; a later fetch of the same rate does not change it.';

CREATE INDEX IF NOT EXISTS idx_fx_rates_pair_date ON ${schema}.fx_rates (base_currency, quote_currency, rate_date DESC);
