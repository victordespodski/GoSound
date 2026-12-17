# Audio storage and media limits

`AudioStore` accepts WAV, MP3 and OGG filenames between 12 bytes and 10 MB. It checks the extension and leading signature bytes. It does not fully decode the recording or perform malware scanning; a successful upload is not a guarantee of valid duration or sound quality.

The default directory is `GoSound.Web/App_Data/audio`, outside `wwwroot`. Set `Audio:Root` through configuration to choose a different location. The application process needs read and write access. Back up this directory together with the SQL database.

The server generates a GUID filename and retains the permitted extension. It never uses the original filename as a storage path. `AudioKey` contains that generated key. Path resolution accepts only the expected key format and rejects directory components.

`EpisodesController.Audio` checks publication or ownership before returning the physical recording. Range processing is enabled, allowing byte-range responses used for seeking. Raw uploads are not exposed as static public assets.

Files are removed after the database delete succeeds. Database transactions do not cover the filesystem: disk permission or hardware failures can require manual cleanup. Do not delete the entire audio directory while the site is running.
