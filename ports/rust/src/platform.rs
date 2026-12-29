use icu_normalizer::ComposingNormalizerBorrowed;

pub fn normalize(s: &str, compatibility: bool) -> String {
    let form = if compatibility {
        ComposingNormalizerBorrowed::new_nfkc()
    } else {
        ComposingNormalizerBorrowed::new_nfc()
    };
    form.normalize(s).into_owned()
}

// Apple CommonCrypto and OpenSSL both write a 32-byte SHA-256 digest.
#[cfg(target_vendor = "apple")]
unsafe extern "C" {
    fn CC_SHA256(src: *const u8, len: u32, dst: *mut u8) -> *mut u8;
}
#[cfg(not(target_vendor = "apple"))]
#[link(name = "crypto")]
unsafe extern "C" {
    fn SHA256(src: *const u8, len: usize, dst: *mut u8) -> *mut u8;
}

pub fn digest(s: &str) -> String {
    let mut dst = [0u8; 32];
    // SAFETY: src spans s.len() bytes, dst is a separate 32-byte output.
    let ptr = unsafe {
        #[cfg(target_vendor = "apple")]
        { CC_SHA256(s.as_ptr(), s.len().try_into().expect("configuration too large"), dst.as_mut_ptr()) }
        #[cfg(not(target_vendor = "apple"))]
        { SHA256(s.as_ptr(), s.len(), dst.as_mut_ptr()) }
    };
    assert_eq!(ptr, dst.as_mut_ptr());
    dst.iter().map(|b| format!("{b:02x}")).collect()
}
