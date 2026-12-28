public static class Scripts
{
    public static string ForumSlot(int forumId)
    {
        return "__azForum" + forumId;
    }

    public static string ForumKick(int forumId)
    {
        string slot = ForumSlot(forumId);
        return @"(function () {
  var slot = '" + slot + @"';
  window[slot] = '';
  (async () => {
    try {
      const url = '/forums/" + forumId + @"/?order=post_date&direction=desc';
      const r = await fetch(url, {credentials: 'include', cache: 'no-store'});
      const h = await r.text();
      if (h.indexOf('structItem--thread') < 0 && (h.indexOf('mit_ck_p2') >= 0 || h.indexOf('mitelis') >= 0 || h.length < 3000)) {
        window[slot] = JSON.stringify({Ok: false, Challenge: true, Error: ''});
        return;
      }
      const doc = new DOMParser().parseFromString(h, 'text/html');
      const nodes = [].slice.call(doc.querySelectorAll('.structItem--thread'));
      const items = [];
      for (const it of nodes) {
        const m = /js-threadListItem-([0-9]+)/.exec(it.className || '');
        const a = it.querySelector('.structItem-title a[data-tp-primary]');
        if (!m || !a) continue;
        const tm = it.querySelector('.structItem-startDate time');
        const lbl = it.querySelector('.structItem-title a.labelLink .label');
        const ts = tm ? parseInt(tm.getAttribute('data-timestamp') || '0', 10) : 0;
        const dd = tm ? (tm.getAttribute('data-date') || '') : '';
        const tt = tm ? (tm.getAttribute('data-time') || '') : '';
        items.push({
          Id: m[1],
          Url: a.href,
          Title: (a.innerText || '').replace(/\s+/g, ' ').trim(),
          Author: it.getAttribute('data-author') || '',
          Prefix: lbl ? (lbl.innerText || '').trim() : '',
          Timestamp: ts,
          TimeText: (dd + ' ' + tt).trim(),
          Sticky: !!it.querySelector('.structItem-status--sticky')
        });
      }
      window[slot] = JSON.stringify({Ok: true, Challenge: false, Error: '', Items: items});
    } catch (e) {
      window[slot] = JSON.stringify({Ok: false, Challenge: false, Error: (e && (e.stack || e.message)) || String(e)});
    }
  })();
  return 1;
})()";
    }

    public static string ForumRead(int forumId)
    {
        return "window['" + ForumSlot(forumId) + "'] || ''";
    }
}
