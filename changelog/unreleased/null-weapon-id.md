type: fix

`FactionLoader.Load` throws `InvalidOperationException` naming the unit when a `weaponSystemIds` entry is null or empty, instead of `ArgumentNullException`.
