import { t } from "../session.js";
import { nav } from "../router.js";
import { el } from "../dom.js";
import { groupsStub } from "../groups-stub.js";

function kibInput(value) {
  return el("input", { type: "number", min: "1", value: String(Math.max(1, Math.round(value / 1024))) });
}

export function GroupPolicyPage(groupId) {
  const p = groupsStub.policy(groupId);
  const photo = el("input", { type: "checkbox" });
  photo.checked = p.allowPhoto;
  const video = el("input", { type: "checkbox" });
  video.checked = p.allowVideo;
  const voice = el("input", { type: "checkbox" });
  voice.checked = p.allowVoice;
  const other = el("input", { type: "checkbox" });
  other.checked = p.allowOtherBinary;
  const maxPhoto = kibInput(p.maxPhotoBytes);
  const maxVideo = kibInput(p.maxVideoBytes);
  const maxVoice = kibInput(p.maxVoiceBytes);
  const maxOther = kibInput(p.maxOtherBinaryBytes);
  const err = el("div", { class: "err", hidden: true });

  function row(label, toggle, max) {
    return el(
      "div",
      { class: "row" },
      el("label", null, toggle, " ", label),
      max,
      el("span", { class: "muted" }, "KiB")
    );
  }

  return el(
    "div",
    { class: "screen stack" },
    el("h2", null, t("groups.policy.title")),
    el("p", { class: "muted" }, t("groups.policy.hint")),
    row(t("groups.policy.photo"), photo, maxPhoto),
    row(t("groups.policy.video"), video, maxVideo),
    row(t("groups.policy.voice"), voice, maxVoice),
    row(t("groups.policy.other"), other, maxOther),
    err,
    el(
      "button",
      {
        onclick: () => {
          try {
            groupsStub.setPolicy(groupId, {
              allowPhoto: photo.checked,
              allowVideo: video.checked,
              allowVoice: voice.checked,
              allowOtherBinary: other.checked,
              maxPhotoBytes: Number(maxPhoto.value) * 1024,
              maxVideoBytes: Number(maxVideo.value) * 1024,
              maxVoiceBytes: Number(maxVoice.value) * 1024,
              maxOtherBinaryBytes: Number(maxOther.value) * 1024
            });
            window.alert(t("groups.policy.saved"));
            nav(`/app/groups/${groupId}`);
          } catch (e) {
            err.hidden = false;
            err.textContent = e instanceof Error ? e.message : String(e);
          }
        }
      },
      t("groups.policy.save")
    ),
    el("button", { class: "ghost", onclick: () => nav(`/app/groups/${groupId}`) }, t("common.back"))
  );
}
