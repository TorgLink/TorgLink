import { t } from "../session.js";
import { nav } from "../router.js";
import { el } from "../dom.js";
import { groupsStub } from "../groups-stub.js";

export function GroupJoinPage() {
  const id = el("input", { placeholder: t("groups.join.id_ph") });
  const err = el("div", { class: "err", hidden: true });

  return el(
    "div",
    { class: "screen stack" },
    el("h2", null, t("groups.join.title")),
    el("p", { class: "muted" }, t("groups.join.hint")),
    el("label", null, t("groups.join.id")),
    id,
    err,
    el(
      "button",
      {
        onclick: () => {
          try {
            const g = groupsStub.join((id.value || "").trim());
            nav(`/app/groups/${g.groupId}/pending`);
          } catch (e) {
            err.hidden = false;
            err.textContent = e instanceof Error ? e.message : String(e);
          }
        }
      },
      t("groups.join.action")
    ),
    el("button", { class: "ghost", onclick: () => nav("/app/groups") }, t("common.back"))
  );
}
