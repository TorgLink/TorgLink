import { t } from "../session.js";
import { nav } from "../router.js";
import { el } from "../dom.js";
import { groupsStub } from "../groups-stub.js";

export function GroupCreatePage() {
  const name = el("input", { placeholder: t("groups.create.name_ph") });
  const desc = el("textarea", { placeholder: t("groups.create.description_ph"), rows: "3" });
  const err = el("div", { class: "err", hidden: true });

  return el(
    "div",
    { class: "screen stack" },
    el("h2", null, t("groups.create.title")),
    el("p", { class: "muted" }, t("groups.create.hint")),
    el("label", null, t("groups.create.name")),
    name,
    el("label", null, t("groups.create.description")),
    desc,
    err,
    el(
      "button",
      {
        onclick: () => {
          try {
            const g = groupsStub.create({ name: name.value, description: desc.value });
            window.alert(t("groups.create.created", g.name));
            nav(`/app/groups/${g.groupId}`);
          } catch (e) {
            err.hidden = false;
            err.textContent = e instanceof Error ? e.message : String(e);
          }
        }
      },
      t("groups.create.action")
    ),
    el("button", { class: "ghost", onclick: () => nav("/app/groups") }, t("common.back"))
  );
}
