
<script setup lang="ts">
</script>

<template>
  <main class="quiz-page">

    <section class="quiz-container">
      <iframe
        src="/quiz/Wasserspiel-Quiz.html"
        title="Wasser- und Plastikquiz"
        class="quiz-frame"
      ></iframe>
    </section>

    <div class="quiz-back">
      <RouterLink to="/">
        ← Zurück zur Startseite
      </RouterLink>
    </div>
  </main>
</template>

<style scoped>
.quiz-page {
  min-height: 100vh;
  background: #f5f4ef;
  color: #1e222c;
}

.quiz-container {
  padding: 2rem 7%;
  background: #1e222c;
}

.quiz-frame {
  display: block;
  width: 100%;
  height: 900px;
  border: none;
  border-radius: 12px;
  background: white;
}

.quiz-back {
  display: flex;
  justify-content: flex-end;
  padding: 1.8rem 7%;
}

.quiz-back a {
  color: #1e222c;
  font-weight: 800;
  text-decoration: none;
  border-bottom: 2px solid #d9a477;
  padding-bottom: 0.4rem;
}

@media (max-width: 700px) {

  .quiz-container {
    padding: 1.5rem 4%;
  }

  .quiz-frame {
    height: 1100px;
  }
}
</style>
