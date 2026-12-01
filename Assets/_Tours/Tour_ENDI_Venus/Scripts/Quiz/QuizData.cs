using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class QuizQuestion
{
    [TextArea(1, 3)] public string text;
    [Tooltip("От 2 до 4 вариантов, в порядке А, Б, В, Г")] public string[] answers = new string[4];
    [Tooltip("Номер верного варианта: 0 = А, 1 = Б, 2 = В, 3 = Г")] public int correctIndex;
}

[Serializable]
public class QuizResultTier
{
    [Tooltip("Минимум верных ответов для этой реплики. Берётся самая высокая подходящая строка.")]
    public int minCorrect;
    [Tooltip("Заголовок на панели итога")] public string title;
    [Tooltip("ID реплики помощника из LineLibrary")] public string lineId;
}

[CreateAssetMenu(menuName = "VR Scenario/Quiz Data", fileName = "Quiz_")]
public class QuizData : ScriptableObject
{
    public List<QuizQuestion> questions = new List<QuizQuestion>();
    public List<QuizResultTier> tiers = new List<QuizResultTier>();
    [Tooltip("Реплика после итога («отправимся в новое приключение»), пусто = нет")]
    public string finalLineId;

    public QuizResultTier GetTier(int correct)
    {
        QuizResultTier best = null;
        foreach (var t in tiers)
        {
            if (t.minCorrect <= correct && (best == null || t.minCorrect > best.minCorrect)) best = t;
        }
        return best;
    }

    [ContextMenu("Проверить квиз")]
    private void Validate()
    {
        int errors = 0;
        for (int i = 0; i < questions.Count; i++)
        {
            var q = questions[i];
            if (string.IsNullOrWhiteSpace(q.text))
            {
                Debug.LogError($"Вопрос {i + 1}: пустой текст", this);
                errors++;
            }
            if (q.answers == null || q.answers.Length < 2 || q.answers.Length > 4)
            {
                Debug.LogError($"Вопрос {i + 1}: нужно от 2 до 4 вариантов", this);
                errors++;
                continue;
            }
            if (q.correctIndex < 0 || q.correctIndex >= q.answers.Length)
            {
                Debug.LogError($"Вопрос {i + 1}: верный вариант {q.correctIndex} вне диапазона", this);
                errors++;
            }
            foreach (var a in q.answers)
            {
                if (string.IsNullOrWhiteSpace(a))
                {
                    Debug.LogError($"Вопрос {i + 1}: пустой вариант ответа", this);
                    errors++;
                }
            }
        }
        for (int score = 0; score <= questions.Count; score++)
        {
            if (GetTier(score) == null)
            {
                Debug.LogError($"Нет итоговой реплики для {score} верных ответов (добавьте строку с minCorrect 0)", this);
                errors++;
            }
        }
        Debug.Log(errors == 0 ? $"Квиз в порядке: {questions.Count} вопросов" : $"Ошибок: {errors}", this);
    }
}
