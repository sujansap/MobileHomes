# Online demo

A free copy of the app with made-up data, to send to people who want to try it. The
website always opens at once; the server sleeps after 15 minutes without visitors and
needs about a minute to wake up. **Every start deletes everything** and loads the
made-up data again.

Never put real residents in the demo, and never use these settings for the real park.

## Set up (once)
`render.yaml` must be on `main` first. The names of buttons can differ a little; both
sites change them now and then.

1. **Choose a demo password** of at least 12 characters that you use nowhere else. You
   will send it to other people.
2. **Database:** create a free account on [neon.com](https://neon.com) and a new project.
   - Region: **AWS Europe (Frankfurt)**. It cannot be changed later.
   - Create a database named exactly **`mobilehomes_demo`**. The app refuses to start
     on a name that does not end in `_demo`.
   - Click *Connect*, choose that database and the **.NET** format, and turn
     *connection pooling* off. Copy the text that starts with `Host=`.
   - Check that the text contains `Database=mobilehomes_demo`. Neon selects its own
     default database, `neondb`, first.
3. **App:** create a free account on [render.com](https://render.com), choose
   *New → Blueprint*, and give it access to this GitHub repository.
   - `ConnectionStrings__Default`: the text from step 2.
   - `Demo__Password`: the password from step 1.
   - Check that both services are free before you confirm.
4. **Check the address of the API.** Open `mobilehomes-demo-api` in Render. If its
   address is not `https://mobilehomes-demo-api.onrender.com` (the name was taken),
   put the real address in `render.yaml` under `routes`, and merge that into `main`.
5. Open the address of `mobilehomes-demo` and log in.

## Send the link
Put this in your email:
- the address of `mobilehomes-demo`;
- Owner: `eigenaar@demo.example` (already filled in);
- Helper: `hulp@demo.example`, to show what a helper cannot see;
- the demo password, the same for both;
- that the first visit can take about a minute, and that entries are wiped regularly.

Standplaats 7 shows the most: partners, earlier owners, notes and documents.

## Later
- **Update:** Render rebuilds the demo after every merge into `main`.
- **Change the password:** change `Demo__Password` in Render. It restarts and resets.
- **Reset now:** restart `mobilehomes-demo-api` in Render.
- **Take offline:** suspend both services in Render.

## When it does not start
Look at the logs of `mobilehomes-demo-api`:

| Message | Cause |
|---|---|
| `only runs on a database whose name ends in '_demo'` | Wrong database in the connection string; see below |
| `Demo:Password must have at least 12 characters` | Password missing or too short |
| `Connection string 'Default' is missing` | `ConnectionStrings__Default` is empty |

**Wrong database, `(found 'neondb')`:** the connection string still names Neon's default
database. Creating `mobilehomes_demo` in Neon is not enough:
1. In Render, open `mobilehomes-demo-api` → *Environment* and change `Database=neondb`
   to `Database=mobilehomes_demo` in `ConnectionStrings__Default`.
2. Save **and deploy**; saving only does not restart the app with the new value.
3. Read the log of the newest deploy. Older deploys keep showing the old error.

If the API runs but the website keeps waiting, the address from step 4 is wrong. Free
plans also have monthly limits; when one is used up, the demo stops until next month.
