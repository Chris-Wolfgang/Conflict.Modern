type: fix

`FactionLoader.Load` requires every field of a faction, weapon and unit and rejects unknown or misspelled ones, naming the field, instead of filling in 0, false or the first enum value.
