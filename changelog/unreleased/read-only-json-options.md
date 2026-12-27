type: fix

`FactionLoader.JsonOptions` is read-only from the start, so host code can no longer change how faction files are parsed; copy it to use different settings.
