/** Voice recognition languages the API accepts (SpeechLanguages on the server): zh-CN, zh-TW, en-US. */
export const VOICE_LANGUAGES = ["cn", "tw", "en"] as const;
export type VoiceLanguage = (typeof VOICE_LANGUAGES)[number];
