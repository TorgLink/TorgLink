import { t } from "../session.js";
import { nav } from "../router.js";
import { el } from "../dom.js";
import { groupsStub } from "../groups-stub.js";

export function GroupPendingPage(groupId) {
  const g = groupsStub.get(groupId);
  return el(
    "div",
    { class: "screen stack" },
    el("h2", null, t("groups.pending.title")),
    el("div", { class: "title" }, g?.name || t("groups.pending.unknown_name")),
    el("p", null, t("groups.pending.waiting")),
    el("p", { class: "muted" }, t("groups.pending.body")),
    el("button", { onclick: () => nav("/app/groups") }, t("common.back"))
  );
}
