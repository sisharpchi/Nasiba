import type { Release } from "./release";

export function LandingPage({ release }: { release: Release }) {
  return (
    <>
      <header>
        <span className="wordmark">Nasiba</span>
        <a href={release.partnerUrl ?? "#hamkor"}>Hamkor bo‘lish</a>
      </header>
      <main>
        <section className="hero" aria-labelledby="hero">
          <div>
            {release.appUrl ? (
              <a className="launch" href={release.appUrl}>
                Nasiba ilovasini yuklab olish
              </a>
            ) : (
              <span className="launch">Sinov savdosi tayyorlanmoqda</span>
            )}
            <h1 id="hero">
              Yaqin do‘kondan chegirmali oziq-ovqatni band qiling
            </h1>
            <p>
              Mahsulot yoki to‘plamni tanlang. Nasiba orqali band qiling va
              belgilangan vaqtda filialdan olib keting.
            </p>
            {release.coverage && <p>Sinov hududi · {release.coverage}</p>}
          </div>
          <section className="offers" aria-labelledby="offers">
            <h2 className="visually-hidden" id="offers">
              Taklif namunalari
            </h2>
            <article className="offer">
              <p>Alohida mahsulot</p>
              <h3>Kefir · 500 ml</h3>
              <strong>8 000 so‘m</strong>
              <p>
                Yaroqlilik sanasi 15-dekabr
                <br />
                Olib ketish 14-dekabr, 18:00–20:00
              </p>
            </article>
            <article className="offer">
              <p>Tarkibi o‘zgaruvchan to‘plam</p>
              <h3>Nonvoyxona to‘plami</h3>
              <strong>15 000 so‘m</strong>
              <p>
                Tarkib kunlik mahsulotlarga bog‘liq. Bug‘doy va sut bo‘lishi
                mumkin.
                <br />
                Olib ketish 14-dekabr, 18:00–20:00
              </p>
            </article>
            <span className="note">
              Narxlar va sanalar misol uchun berilgan.
            </span>
          </section>
        </section>
        <section className="steps" aria-labelledby="steps">
          <h2 id="steps">Buyurtma qanday olinadi?</h2>
          <ol>
            <li>
              <strong>Taklifni toping</strong>
              <p>
                Ilovada hududni tanlang. Narx va olib ketish vaqtini ko‘ring.
              </p>
            </li>
            <li>
              <strong>Band qiling va to‘lang</strong>
              <p>
                Buyurtmani tasdiqlang va ajratilgan vaqt ichida Click orqali
                to‘lang.
              </p>
            </li>
            <li>
              <strong>Tayyor buyurtmani oling</strong>
              <p>
                Belgilangan vaqtda filialga boring. Xodimga ilovadagi QR kodni
                ko‘rsating.
              </p>
            </li>
          </ol>
        </section>
        <section className="partner" id="hamkor" aria-labelledby="partner">
          <h2 id="partner">Nasiba bilan hamkor bo‘ling</h2>
          <div>
            <p>
              Do‘kon yoki nonvoyxonangizda sotuvga yaroqli mahsulotlarni taklif
              sifatida joylang.
            </p>
            {release.partnerUrl ? (
              <a href={release.partnerUrl}>Hamkorlik bo‘yicha bog‘lanish</a>
            ) : (
              <p className="note">
                Hamkorlik uchun aloqa kanali va sinov savdosi hududi
                tasdiqlangach shu yerda e’lon qilinadi.
              </p>
            )}
          </div>
        </section>
      </main>
      <footer className="note">Nasiba</footer>
    </>
  );
}
